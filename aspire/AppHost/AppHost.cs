var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume();
var appdb = postgres.AddDatabase("appdb");

var api = builder.AddDotnetProject("api", "../../api/src/Api/DefaultProject.Api.csproj")
    .WithReference(appdb)
    .WaitFor(appdb);

var bff = builder.AddDotnetProject("bff", "../../ui/bff/DefaultProject.Bff.csproj")
    .WithReference(api)
    .WaitFor(api);

// `ng serve` ignores PORT, so the dev server keeps Angular's default 4200 and Aspire doesn't proxy it.
// proxy.conf.mjs forwards /api to the BFF using the services__bff__* variables WithReference sets.
builder.AddJavaScriptApp("web", "../../ui/web")
    .WithRunScript("start")
    .WithHttpEndpoint(port: 4200, isProxied: false)
    .WithReference(bff)
    .WaitFor(bff);

await builder.Build().RunAsync();
