using Csiusa.Api;
using Csiusa.Booking.Infra;
using Csiusa.Booking.Infra.DAL;
using Csiusa.Identity.Infra;
using Csiusa.Operations.Infra;
using Csiusa.ServiceDefaults;
using JasperFx;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddHttp();
builder.AddClock();

var connectionString = builder.AddDatabase(migrateOnStartup: services => services.AddMigration<BookingDbContext>());

builder.AddMessaging(connectionString, addModules: opts =>
{
    opts.AddIdentityModule();
    opts.AddBookingModule(connectionString);
    opts.AddOperationsModule();
});

var app = builder.Build();

app.UseHttp();
app.MapDefaultEndpoints();
app.MapIdentityModule();
app.MapBookingModule();
app.MapOperationsModule();

return await app.RunJasperFxCommands(args);
