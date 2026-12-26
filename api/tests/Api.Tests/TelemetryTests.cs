using System.Diagnostics;
using System.Net.Http.Json;
using System.Reflection;
using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.IntegrationEvents.Booking;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.Tracking;

namespace Csiusa.Api.Tests;

// What the API sends to the OTLP endpoint (ADR-0007), read from in-memory exporters beside the real ones.
public sealed class TelemetryTests(ApiFactory factory) : ApiTest(factory)
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private static readonly string EventIdentity =
        typeof(BookingConfirmed).GetCustomAttribute<MessageIdentityAttribute>()?.Alias
        ?? throw new InvalidOperationException("BookingConfirmed has no [MessageIdentity].");

    [Fact]
    public async Task A_booking_is_one_trace_from_the_request_to_the_handled_event()
    {
        var request = await ConfirmBookingAsync();

        var confirm = await WaitForAsync(() => Factory.Telemetry.Spans.FirstOrDefault(span =>
            span.Source.Name == BookingTelemetry.Name && Equals(span.GetTagItem("booking.id"), request.BookingId)));
        var trace = await WaitForAsync(() =>
        {
            // A queued message's span is named by its message identity, an invoked command's by its type.
            var spans = Factory.Telemetry.Spans.Where(span => span.TraceId == confirm.TraceId).ToList();
            return spans.Exists(span => span.DisplayName == EventIdentity) ? spans : null;
        });

        Assert.Equal("confirmed", confirm.GetTagItem("booking.outcome"));
        Assert.Contains(trace, span => span.Source.Name == "Microsoft.AspNetCore");
        Assert.Contains(trace, span => span.Source.Name == "Wolverine" && span.DisplayName == typeof(ConfirmBooking).FullName);
        Assert.Contains(trace, span => span.Source.Name == "Npgsql");
    }

    [Fact]
    public async Task Database_work_outside_any_request_or_message_is_not_exported()
    {
        // Wolverine polls its tables every few seconds, each poll a root Npgsql span: wait to see one start.
        var background = new TaskCompletionSource<Activity>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Npgsql",
            // PropagationData: listening must not make a span recorded that the pipeline would drop.
            Sample = (ref _) => ActivitySamplingResult.PropagationData,
            ActivityStopped = activity =>
            {
                if (activity.ParentSpanId == default)
                {
                    background.TrySetResult(activity);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);

        var root = await background.Task.WaitAsync(Patience);

        Assert.DoesNotContain(Factory.Telemetry.Spans, span => span.SpanId == root.SpanId);
        Assert.DoesNotContain(Factory.Telemetry.Spans, span => span.Source.Name == "Npgsql" && span.ParentSpanId == default);
    }

    [Fact]
    public async Task Calls_to_alive_are_not_exported_but_calls_to_health_are()
    {
        var client = Factory.CreateClient();
        (await client.GetAsync("/alive")).EnsureSuccessStatusCode();
        (await client.GetAsync("/health")).EnsureSuccessStatusCode();

        // Called second, so once its span is out, one for /alive would be too.
        await WaitForAsync(() => Factory.Telemetry.Spans.FirstOrDefault(span => Equals(span.GetTagItem("url.path"), "/health")));

        Assert.DoesNotContain(Factory.Telemetry.Spans, span => Equals(span.GetTagItem("url.path"), "/alive"));
    }

    [Fact]
    public async Task Startup_migrations_are_a_span_with_their_sql_beneath_it()
    {
        var migrate = await WaitForAsync(() => Factory.Telemetry.Spans.FirstOrDefault(span =>
            span.Source.Name == "Csiusa.Api.Migrations" && span.DisplayName == "migrate BookingDbContext"));

        Assert.Equal(ActivityStatusCode.Unset, migrate.Status);
        Assert.Contains(Factory.Telemetry.Spans, span => span.Source.Name == "Npgsql" && span.ParentSpanId == migrate.SpanId);
    }

    [Fact]
    public void Migrations_run_after_telemetry_starts_and_before_Wolverine()
    {
        var order = Factory.Services.GetServices<IHostedService>().Select(service => service.GetType().Name).ToList();

        var telemetry = order.IndexOf("TelemetryHostedService");
        var migrations = order.FindIndex(name => name.StartsWith("MigrationHostedService", StringComparison.Ordinal));
        var wolverine = order.IndexOf("WolverineRuntime");

        Assert.True(telemetry >= 0 && migrations > telemetry && wolverine > migrations, string.Join(", ", order));
    }

    [Fact]
    public async Task Metrics_come_from_the_api_wolverine_postgres_and_the_booking_module()
    {
        await ConfirmBookingAsync();

        Factory.Telemetry.Metrics.Clear();
        Assert.True(Factory.Services.GetRequiredService<MeterProvider>().ForceFlush());
        var meters = Factory.Telemetry.Metrics.Select(metric => metric.MeterName).ToHashSet();

        Assert.Contains("Microsoft.AspNetCore.Hosting", meters);
        Assert.Contains("Wolverine", meters);
        Assert.Contains("Npgsql", meters);
        Assert.Contains(Factory.Telemetry.Metrics, metric =>
            metric.MeterName == BookingTelemetry.Name && metric.Name == "csiusa.booking.bookings.confirmed");
    }

    [Fact]
    public async Task Every_message_logs_its_start_and_success_at_information_in_the_trace()
    {
        var request = await ConfirmBookingAsync();
        var confirm = await WaitForAsync(() => Factory.Telemetry.Spans.FirstOrDefault(span =>
            span.Source.Name == BookingTelemetry.Name && Equals(span.GetTagItem("booking.id"), request.BookingId)));

        var command = await WaitForLogsAsync(confirm.TraceId, typeof(ConfirmBooking));
        var integrationEvent = await WaitForLogsAsync(confirm.TraceId, typeof(BookingConfirmed));

        // [Audit] puts the booking's id in the command's logs.
        Assert.Contains(command, log => log.FormattedMessage!.Contains(request.BookingId.ToString(), StringComparison.Ordinal));
        Assert.NotEmpty(integrationEvent);
    }

    private async Task<ConfirmBookingRequest> ConfirmBookingAsync()
    {
        var startsAt = ApiFactory.Now.AddDays(1);
        var request = new ConfirmBookingRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            startsAt, startsAt.AddMinutes(30));
        var client = Factory.CreateClient();
        await Factory.Services.TrackActivity()
            .Timeout(Patience)
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
                (await client.PostAsJsonAsync("/bookings", request)).EnsureSuccessStatusCode()));
        return request;
    }

    // A message's start and success logs, both at Information, under its type's category.
    private Task<List<OpenTelemetry.Logs.LogRecord>> WaitForLogsAsync(ActivityTraceId trace, Type message) =>
        WaitForAsync(() =>
        {
            var logs = Factory.Telemetry.Logs
                .Where(log => log.TraceId == trace && log.CategoryName == message.FullName && log.LogLevel == LogLevel.Information)
                .ToList();
            return logs.Count >= 2 ? logs : null;
        });

    // Spans are exported as they end and logs as they are written, so either may trail the response a little.
    private static async Task<T> WaitForAsync<T>(Func<T?> find) where T : class
    {
        using var timeout = new CancellationTokenSource(Patience);
        while (true)
        {
            if (find() is { } found)
            {
                return found;
            }

            if (timeout.IsCancellationRequested)
            {
                throw new TimeoutException("The expected telemetry was not exported in time.");
            }

            await Task.Delay(50, CancellationToken.None);
        }
    }
}
