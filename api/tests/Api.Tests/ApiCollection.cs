namespace Csiusa.Api.Tests;

// Every API test shares one ApiFactory, so one Postgres container and one host start per test run.
// Tests in one collection run one at a time, which the per-test reset needs.
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "API";
}
