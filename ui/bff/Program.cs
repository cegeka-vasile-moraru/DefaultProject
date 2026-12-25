using Csiusa.Bff;
using Csiusa.Bff.Auth;
using Csiusa.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddClientRateLimiting(builder.Configuration);
builder.Services.AddErrorSimulation();
builder.AddSignIn();

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver()
    .AddAccessTokenForwarding();

var app = builder.Build();

// Forwarded headers first: the limiter needs the real client, and sign-in the real host.
app.UseForwardedHeaders();
app.UseRateLimiter();
app.UseCsrfHeader();
app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();

// Runtime config for the Angular app. Never a secret: the browser sees all of it.
app.MapGet("/api/config", (IConfiguration config, IHostEnvironment env) => Results.Ok(new
{
    environment = env.EnvironmentName,
    apiBasePath = "/api",
    features = config.GetSection("Ui:Features").Get<Dictionary<string, bool>>() ?? [],
}));

app.MapAuth();
app.MapErrorSimulation();

// A route that asks for a signed-in user answers 401: by default it would redirect the call to a login page.
app.MapReverseProxy().DisableCookieRedirect();

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapFallbackToFile("index.html");

await app.RunAsync();
