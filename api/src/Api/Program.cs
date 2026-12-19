using Csiusa.Booking.Infra;
using Csiusa.Booking.Infra.DAL;
using Csiusa.Identity.Infra;
using Csiusa.Operations.Infra;
using Csiusa.Time;
using Csiusa.Validation;
using JasperFx;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Postgresql;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddOpenApi();

// Every error response is an RFC 9457 ProblemDetails (application/problem+json): the ones endpoints return
// (ErrorOrResults.ToProblem), unhandled exceptions, and bare status codes (an unknown route, an unreadable body).
// ASP.NET Core adds type, title, status and traceId; instance names the request that failed.
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Instance ??= context.HttpContext.Request.Path);

// Handlers read the clock through IDateTimeProvider, never DateTime.UtcNow, so tests can fix the time.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IDateTimeProvider, DateTimeProvider>();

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

    // ADR-0006: a command's FluentValidation validators run before its handler, and their failures come back
    // to the endpoint as ErrorOr validation errors, like a domain rule's.
    opts.UseCommandValidation();

    opts.AddIdentityModule();
    opts.AddBookingModule(connectionString);
    opts.AddOperationsModule();
});

var app = builder.Build();

// An exception the code did not expect becomes a 500 ProblemDetails, without its details; it is still logged.
// A bad request (unreadable JSON) keeps its 400.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    // Development only: the OpenAPI document (/openapi/v1.json) and Scalar, an API explorer over it (/scalar).
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// On for local dev, tests and docker-compose. Deployed environments should apply migrations
// as a pipeline step instead (still to decide with the CD pipeline).
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<BookingDbContext>().Database.MigrateAsync();
}

app.MapDefaultEndpoints();
app.MapIdentityModule();
app.MapBookingModule();
app.MapOperationsModule();

return await app.RunJasperFxCommands(args);
