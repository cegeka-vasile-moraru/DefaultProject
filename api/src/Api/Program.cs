using DefaultProject.Modules.Admin;
using DefaultProject.Modules.Booking;
using DefaultProject.Modules.Booking.Infrastructure;
using DefaultProject.Modules.Users;
using JasperFx;
using Microsoft.EntityFrameworkCore;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Postgresql;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("appdb")
    ?? throw new InvalidOperationException("Connection string 'appdb' is missing.");

// ADR-0003: Wolverine is both mediator and message bus, on durable local queues with no broker.
builder.Host.UseWolverine(opts =>
{
    opts.PersistMessagesWithPostgresql(connectionString, "wolverine");
    opts.UseEntityFrameworkCoreTransactions();
    opts.Policies.AutoApplyTransactions();
    opts.Policies.UseDurableLocalQueues();

    // Modular monolith: one message may be handled in several modules, so the Inbox
    // dedupes by message id + destination rather than id alone.
    opts.Durability.MessageIdentity = MessageIdentity.IdAndDestination;

    opts.AddUsersModule();
    opts.AddBookingModule(connectionString);
    opts.AddAdminModule();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// On for local dev, tests and docker-compose. Deployed environments should apply migrations
// as a pipeline step instead (still to decide with the CD pipeline).
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<BookingDbContext>().Database.MigrateAsync();
}

app.MapDefaultEndpoints();
app.MapUsersModule();
app.MapBookingModule();
app.MapAdminModule();

return await app.RunJasperFxCommands(args);
