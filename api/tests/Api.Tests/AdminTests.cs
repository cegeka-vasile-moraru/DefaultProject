using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Csiusa.IntegrationEvents.Operations;
using Wolverine;
using Wolverine.Tracking;

namespace Csiusa.Api.Tests;

// The admin tools fail as real code does: the same ProblemDetails, retries, dead letters and traces.
public sealed class AdminTests(ApiFactory factory) : ApiTest(factory)
{
    private const string Errors = "/operations/admin/errors";

    [Theory]
    [InlineData("BrokenRule", HttpStatusCode.BadRequest)]
    [InlineData("NotSignedIn", HttpStatusCode.Unauthorized)]
    [InlineData("NotAllowed", HttpStatusCode.Forbidden)]
    [InlineData("NotFound", HttpStatusCode.NotFound)]
    [InlineData("Conflict", HttpStatusCode.Conflict)]
    [InlineData("UnexpectedFailure", HttpStatusCode.InternalServerError)]
    [InlineData("HandlerException", HttpStatusCode.InternalServerError)]
    [InlineData("NoSuchKind", HttpStatusCode.BadRequest)]
    public async Task Each_kind_of_error_is_a_problem_with_its_status(string kind, HttpStatusCode expected)
    {
        var response = await Factory.CreateClient().PostAsJsonAsync(Errors, new { kind, note = "test" });

        await AssertProblem(response, expected);
    }

    [Fact]
    public async Task Empty_input_names_every_invalid_field()
    {
        var response = await Factory.CreateClient().PostAsJsonAsync(Errors, new { });

        var problem = await AssertProblem(response, HttpStatusCode.BadRequest);
        var fields = problem.GetProperty("errors").EnumerateObject().Select(error => error.Name).ToList();
        Assert.Equal(2, fields.Count);
    }

    [Theory]
    [InlineData("/exception")]
    [InlineData("/database")]
    public async Task An_exception_is_a_500_problem(string path)
    {
        var response = await Factory.CreateClient().GetAsync(Errors + path);

        await AssertProblem(response, HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task An_event_is_handled_in_the_trace_the_response_names()
    {
        var (session, traceId) = await PublishAsync("EventHandled");

        var handled = session.Executed.SingleEnvelope<ErrorSimulated>();
        Assert.Equal(traceId.Split('-')[1], handled.ParentId!.Split('-')[1]);
    }

    [Fact]
    public async Task An_event_that_keeps_failing_is_dead_lettered()
    {
        var (session, _) = await PublishAsync("EventFails");

        Assert.Single(session.MovedToErrorQueue.MessagesOf<ErrorSimulated>());
    }

    [Fact]
    public async Task Health_lists_the_checks_by_name()
    {
        var health = await Factory.CreateClient().GetFromJsonAsync<JsonElement>("/operations/admin/health");

        Assert.Equal("Healthy", health.GetProperty("status").GetString());
        Assert.NotEqual(0, health.GetProperty("checks").GetArrayLength());
    }

    private async Task<(ITrackedSession Session, string TraceId)> PublishAsync(string kind)
    {
        var client = Factory.CreateClient();
        HttpResponseMessage? response = null;
        var session = await Factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .DoNotAssertOnExceptionsDetected()
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
                response = await client.PostAsJsonAsync(Errors, new { kind, note = "test" })));

        Assert.Equal(HttpStatusCode.Accepted, response!.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (session, body.GetProperty("traceId").GetString()!);
    }

    private static async Task<JsonElement> AssertProblem(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.TryGetProperty("traceId", out _));
        return problem;
    }
}
