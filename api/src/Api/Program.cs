using Csiusa.Api;
using Csiusa.ServiceDefaults;
using JasperFx;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddApi();
builder.AddModules();

var app = builder.Build();

app.UseApi();
app.MapDefaultEndpoints();
app.MapModules();

return await app.RunJasperFxCommands(args);
