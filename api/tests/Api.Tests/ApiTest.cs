namespace Csiusa.Api.Tests;

// The base of every API test: joins ApiCollection and starts each test from empty tables, no stored messages,
// no recorded emails and the clock at ApiFactory.Now.
[Collection(ApiCollection.Name)]
public abstract class ApiTest(ApiFactory factory) : IAsyncLifetime
{
    protected ApiFactory Factory { get; } = factory;

    public Task InitializeAsync() => Factory.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;
}
