using System.Collections.Concurrent;
using Csiusa.Operations.Core.Application;
using JasperFx.CommandLine;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Wolverine;

namespace Csiusa.Api.Tests;

// One real Postgres per test run: the Outbox/Inbox guarantees only mean something against a real database.
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public RecordingEmailSender Emails { get; } = new();

    public async Task InitializeAsync()
    {
        // Program ends with RunJasperFxCommands; this lets WebApplicationFactory start the host.
        JasperFxEnvironment.AutoStartHost = true;
        await _postgres.StartAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:appdb", _postgres.GetConnectionString());
        builder.ConfigureServices(services => services.RunWolverineInSoloMode());
        builder.ConfigureTestServices(services => services.AddSingleton<IEmailSender>(Emails));
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

public sealed class RecordingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public IReadOnlyCollection<EmailMessage> Sent => _sent;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }
}
