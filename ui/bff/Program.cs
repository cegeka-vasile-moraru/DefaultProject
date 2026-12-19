using Csiusa.Bff;
using Csiusa.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddClientRateLimiting(builder.Configuration);

// /api/* is forwarded to the domain API (prefix stripped). Auth0 sign-in will sit in front
// of this proxy later; the Angular app never talks to the API directly.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

var app = builder.Build();

// First, so every request counts: static files and the proxy both end the pipeline early.
app.UseRateLimiter();

app.MapDefaultEndpoints();

// Runtime config for the Angular app (read once at startup via provideAppInitializer).
// Only non-secret values belong here: the browser sees all of it.
app.MapGet("/api/config", (IConfiguration config, IHostEnvironment env) => Results.Ok(new
{
    environment = env.EnvironmentName,
    apiBasePath = "/api",
    features = config.GetSection("Ui:Features").Get<Dictionary<string, bool>>() ?? [],
}));

app.MapReverseProxy();

// Production: the BFF also serves Angular's built bundle (copied into wwwroot by the Dockerfile).
// In local dev the Angular dev server serves the UI instead and proxies /api here.
// UseStaticFiles rather than MapStaticAssets: the bundle is copied in after publish, so it
// isn't in the build-time static-assets manifest.
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapFallbackToFile("index.html");

await app.RunAsync();
