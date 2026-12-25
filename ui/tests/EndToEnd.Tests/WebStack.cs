using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Playwright;

namespace Csiusa.EndToEnd.Tests;

// The whole stack, started once per test run from the real AppHost: Postgres, API, BFF and the
// Angular dev server, wired exactly as in local development. One Chromium serves every test; each
// test opens its own browser context, so cookies and storage never leak between tests.
public sealed class WebStack : IAsyncLifetime
{
    // The first run restores npm packages and compiles the Angular app: minutes, not seconds.
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(5);

    private DistributedApplication? _app;
    private IPlaywright? _playwright;

    public Uri WebUrl { get; private set; } = null!;

    public IBrowser Browser { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(StartupTimeout);
        var cancellationToken = timeout.Token;

        // The AppHost builds the API and BFF (`dotnet build`) before starting them. Under a test host,
        // MSBuild's reusable worker nodes outlive that build and hold its output open, so Aspire never
        // sees it finish and nothing starts. Aspire's processes inherit this from the test host.
        Environment.SetEnvironmentVariable("MSBUILDDISABLENODEREUSE", "1");

        // No data volume: a test run never touches the dev database. A free port: a dev session may
        // already have the Angular dev server on 4200. No Infisical: CI has no login for it,
        // so the disposable database gets its password here.
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.AppHost>(
            ["Postgres:DataVolume=false", "Postgres:Password=postgres", $"Web:Port={FreePort()}", "Infisical:Environment="],
            cancellationToken);
        _app = await appHost.BuildAsync(cancellationToken);
        await _app.StartAsync(cancellationToken);

        await _app.ResourceNotifications.WaitForResourceAsync("web", KnownResourceStates.Running, cancellationToken);
        WebUrl = _app.GetEndpoint("web", "http");

        // "Running" only means the dev server process started. The stack is ready once the runtime
        // config answers through the dev server's proxy: Angular compiled, the proxy up, the BFF serving.
        // If the dev server exits first, fail now rather than at the timeout.
        using var stopWatching = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var ready = WaitUntilOkAsync(new Uri(WebUrl, "/api/config"), cancellationToken);
        var webStopped = _app.ResourceNotifications.WaitForResourceAsync(
            "web", KnownResourceStates.TerminalStates, stopWatching.Token);
        if (await Task.WhenAny(ready, webStopped) == webStopped)
        {
            throw new InvalidOperationException(
                $"The Angular dev server stopped ({await webStopped}) before serving; its output is in the test log.");
        }

        await stopWatching.CancelAsync();
        await ready;

        // Downloads Chromium on the first run, then finds it already installed.
        // CI installs it beforehand with its OS dependencies (scripts/e2e.sh).
        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Installing Chromium for Playwright failed with exit code {exitCode}.");
        }

        _playwright = await Playwright.CreateAsync();

        // Headless, except under a debugger: then a visible window, slowed down to follow each step.
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = !Debugger.IsAttached,
            SlowMo = Debugger.IsAttached ? 500 : 0,
        });
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.CloseAsync();
        }

        _playwright?.Dispose();

        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static async Task WaitUntilOkAsync(Uri url, CancellationToken cancellationToken)
    {
        using var http = new HttpClient();
        while (true)
        {
            try
            {
                using var response = await http.GetAsync(url, cancellationToken);
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // Not listening yet.
            }

            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }
    }
}

[CollectionDefinition(Name)]
public sealed class WebStackCollection : ICollectionFixture<WebStack>
{
    public const string Name = "Web stack";
}
