using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Csiusa.Architecture.Tests;

// module-structure.md, "Today: Core + Infra": "Each module owns its data: its own DbContext, its own
// Postgres schema (booking), its own migrations in DAL/Migrations. Modules never read each other's tables."
// DependencyTests keep each module out of the others' code, and so out of their DbContexts.
public sealed class DataOwnershipTests
{
    [Fact]
    public void A_DbContext_lives_in_its_module_s_DAL_with_a_Schema_named_after_the_module()
    {
        var contexts = Codebase.Modules
            .SelectMany(module => module.Types.Where(typeof(DbContext).IsAssignableFrom).Select(context => (module, context)))
            .ToList();

        var wrong = contexts
            .Where(found => found.context.Namespace != $"{found.module.InfraNamespace}.DAL"
                || !string.Equals(SchemaOf(found.context), found.module.Name, StringComparison.OrdinalIgnoreCase))
            .Select(found => $"{found.context.FullName} (Schema: {SchemaOf(found.context) ?? "none"})");

        Assert.NotEmpty(contexts);
        Assert.Empty(wrong);
    }

    [Fact]
    public void Migrations_live_in_DAL_Migrations_and_belong_to_their_own_module_s_DbContext()
    {
        var migrations = Codebase.Modules
            .SelectMany(module => module.InfraTypes
                .Where(type => typeof(Migration).IsAssignableFrom(type) || typeof(ModelSnapshot).IsAssignableFrom(type))
                .Select(migration => (module, migration)))
            .ToList();

        var wrong = migrations
            .Where(found => found.migration.Namespace != $"{found.module.InfraNamespace}.DAL.Migrations"
                || found.migration.GetCustomAttribute<DbContextAttribute>()?.ContextType.Assembly != found.module.Infra)
            .Select(found => found.migration.FullName);

        Assert.NotEmpty(migrations);
        Assert.Empty(wrong);
    }

    // `public const string Schema`: the DbContext's default schema, also used for its migrations history table.
    private static string? SchemaOf(Type context) =>
        context.GetField("Schema", BindingFlags.Public | BindingFlags.Static) is { IsLiteral: true } schema
            ? schema.GetRawConstantValue() as string
            : null;
}
