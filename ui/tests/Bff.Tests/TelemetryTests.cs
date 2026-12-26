using System.Diagnostics;

namespace Csiusa.Bff.Tests;

// How the BFF's requests are named in the traces.
public sealed class TelemetryTests
{
    [Fact]
    public async Task A_forwarded_call_is_named_by_its_path_without_the_ids()
    {
        await using var api = await FakeApi.StartAsync();
        await using var bff = new BffFactory { ApiAddress = api.Address };

        // The id makes the path this test's own: the listener hears the spans of tests running beside it too.
        var span = await SpanOfAsync(bff, $"/api/organizations/{Guid.NewGuid()}/weeks/2026-W52/free-times");

        Assert.Equal("GET /api/organizations/{id}/weeks/2026-W52/free-times", span.DisplayName);
    }

    private static async Task<Activity> SpanOfAsync(BffFactory bff, string path)
    {
        var stopped = new TaskCompletionSource<Activity>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Microsoft.AspNetCore",
            ActivityStopped = activity =>
            {
                if (Equals(activity.GetTagItem("url.path"), path))
                {
                    stopped.TrySetResult(activity);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);

        await bff.CreateBrowser().GetAsync(path);
        return await stopped.Task.WaitAsync(TimeSpan.FromSeconds(30));
    }
}
