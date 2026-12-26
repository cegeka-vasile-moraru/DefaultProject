using System.Globalization;
using Aspire.Hosting.ApplicationModel;
using Csiusa.AppHost;
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

await builder.AddInfisicalSecretsAsync();

// The end-to-end tests start this AppHost too (ui/tests/EndToEnd.Tests). They pass
// Postgres:DataVolume=false to use a disposable database separate from local development, and a free
// Web:Port, so they don't collide with a dev session already on 4200.
// Without a password of ours, Aspire generates one and saves it on the developer's machine.
var postgresPassword = builder.AddParameterFromConfiguration("postgres-password", "Postgres:Password", secret: true);
var postgres = builder.AddPostgres("postgres", password: postgresPassword);
if (builder.Configuration.GetValue("Postgres:DataVolume", defaultValue: true))
{
    postgres.WithDataVolume()
        .WithLifetime(ContainerLifetime.Persistent);
}

var appdb = postgres.AddDatabase("appdb");

var api = builder.AddDotnetProject("api", "../../api/src/Api/Api.csproj")
    .WithSecrets("Booking", "Identity", "Operations", "Auth0:Domain", "Auth0:Audience")
    .WithReference(appdb)
    .WaitFor(appdb)
    .WithHttpHealthCheck("/alive", endpointName: "http")
    // The API's bare address answers 404, so the dashboard links to its OpenAPI page instead.
    .WithUrls(context => context.Urls.ForEach(url =>
    {
        url.DisplayText = $"Scalar ({url.Endpoint?.EndpointName})";
        url.Url = $"{url.Url.TrimEnd('/')}/scalar";
    }));

var bff = builder.AddDotnetProject("bff", "../../ui/bff/Bff.csproj")
    .WithSecrets("Auth0")
    .WithReference(api)
    .WaitFor(api);

// `ng serve` ignores PORT, so the port goes to it as an argument (after `--`, or npm keeps it for
// itself), and Aspire doesn't proxy it. proxy.conf.mjs forwards /api to the BFF using the
// services__bff__* variables WithReference sets.
var webPort = builder.Configuration.GetValue("Web:Port", defaultValue: 4200);
builder.AddJavaScriptApp("web", "../../ui/web")
    .WithRunScript("start")
    .WithArgs("--", "--port", webPort.ToString(CultureInfo.InvariantCulture))
    .WithHttpEndpoint(port: webPort, isProxied: false)
    .WithReference(bff)
    .WaitFor(bff);

await builder.Build().RunAsync();
