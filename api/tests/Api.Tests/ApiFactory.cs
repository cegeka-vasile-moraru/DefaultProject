using System.Collections.Concurrent;
using Csiusa.Operations.Core.Notifications;
using Csiusa.Time;
using JasperFx.CommandLine;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Respawn;
using Respawn.Graph;
using Testcontainers.PostgreSql;
using Wolverine;
using Wolverine.Runtime;

namespace Csiusa.Api.Tests;

// One real Postgres and one host for the whole run (ApiCollection): the Outbox/Inbox guarantees only mean
// something against a real database. ApiTest calls ResetAsync before every test, so tests share nothing.
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // "Now" for every test: far from the real date, so no test depends on when it runs.
    public static readonly DateTimeOffset Now = new(2030, 1, 7, 9, 0, 0, TimeSpan.Zero);

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private Respawner? _respawner;

    public RecordingEmailSender Emails { get; } = new();

    // The clock handlers read through IDateTimeProvider. Only that is replaced, not TimeProvider: Wolverine's
    // own timers (retries, polling) keep real time.
    public FakeTimeProvider Clock { get; } = new(Now);

    // Metrics are only exported on a flush (MeterProvider.ForceFlush) or every 60 seconds.
    public ExportedTelemetry Telemetry { get; } = new();

    public async Task InitializeAsync()
    {
        // Program ends with RunJasperFxCommands; this lets WebApplicationFactory start the host.
        JasperFxEnvironment.AutoStartHost = true;
        await _postgres.StartAsync();
    }

    // Empties every module's tables (not their migration history, not Wolverine's schema), Wolverine's stored
    // messages, the recorded emails, and puts the clock back to Now.
    public async Task ResetAsync()
    {
        // The first call starts the host, which migrates every module's schema.
        var runtime = Services.GetRequiredService<IWolverineRuntime>();

        await using (var connection = new NpgsqlConnection(_postgres.GetConnectionString()))
        {
            await connection.OpenAsync();
            _respawner ??= await Respawner.CreateAsync(connection, new RespawnerOptions
            {
                DbAdapter = DbAdapter.Postgres,
                SchemasToExclude = ["wolverine"],
                TablesToIgnore = [new Table("__EFMigrationsHistory")],
            });
            await _respawner.ResetAsync(connection);
        }

        await runtime.Storage.Admin.ClearAllAsync();
        Emails.Clear();
        // SetUtcNow only moves forward; AdjustTime may go back, as a real clock does when it is reset.
        Clock.AdjustTime(Now);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:appdb", _postgres.GetConnectionString());
        builder.UseSetting("Auth0:Domain", TestTokens.Domain);
        builder.UseSetting("Auth0:Audience", TestTokens.Audience);
        builder.ConfigureServices(services => services.RunWolverineInSoloMode());
        builder.ConfigureTestServices(services =>
        {
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                options.Configuration = TestTokens.Configuration);
            services.AddSingleton<IEmailSender>(Emails);
            services.AddSingleton<IDateTimeProvider>(new DateTimeProvider(Clock));
            services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddInMemoryExporter(Telemetry.Spans));
            services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddInMemoryExporter(Telemetry.Metrics));
            services.ConfigureOpenTelemetryLoggerProvider(logging => logging.AddInMemoryExporter(Telemetry.Logs));
        });
    }

    // Every client is signed in; AuthenticationTests covers the ones that are not.
    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Authorization = new("Bearer", TestTokens.Create());
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

public sealed class RecordingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public IReadOnlyCollection<EmailMessage> Sent => _sent;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public void Clear() => _sent.Clear();
}
