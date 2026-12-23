using Csiusa.Api.ServiceRegistration;
using Csiusa.Booking.Infra;
using Csiusa.Identity.Infra;
using Csiusa.Operations.Infra;
using Csiusa.ServiceDefaults;
using JasperFx;

var builder = WebApplication.CreateBuilder(args);

builder.AddApi();

builder.AddIdentityModule();
builder.AddBookingModule();
builder.AddOperationsModule();

builder.AddMessaging();

var app = builder.Build();

app.UseHttp();
app.MapDefaultEndpoints();
app.MapIdentityModule();
app.MapBookingModule();
app.MapOperationsModule();

return await app.RunJasperFxCommands(args);
