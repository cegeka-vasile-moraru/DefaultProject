namespace Csiusa.Architecture.Tests;

// module-structure.md, "Today: Core + Infra": Infra is everything technical.
//   Api/          minimal API endpoints and their Mapperly mappers
//   Contracts/    DTOs: API requests and responses
//   DAL/          DbContext, repository implementations, Migrations/
//   <Adapter>/    other technical adapters, one folder each (Operations.Infra/Email/)
//   <Module>Module.cs
public sealed class InfraTests
{
    public static TheoryData<string> Modules => Codebase.ModuleNames;

    [Theory]
    [MemberData(nameof(Modules))]
    public void Infra_keeps_everything_but_its_Module_class_in_a_folder(string module)
    {
        var infra = Codebase.Module(module);
        var atRoot = infra.InfraTypes.Where(type => type.Namespace == infra.InfraNamespace).Select(type => type.Name);

        Assert.Equal($"{module}Module", Assert.Single(atRoot));
    }

    // The host reaches endpoints only through Map<Module>Module, so nothing in Api/ is public.
    [Fact]
    public void Infra_Api_holds_only_internal_static_classes()
    {
        var wrong = Codebase.Modules
            .SelectMany(module => module.InfraTypes.Where(type => type.Namespace == $"{module.InfraNamespace}.Api"))
            .Where(type => type.IsPublic || !type.IsStaticClass())
            .Select(type => type.FullName);

        Assert.Empty(wrong);
    }

    // "Domain types never leave the module through the API", and "a future Contracts project may not
    // reference Core": a DTO is built from values only.
    [Fact]
    public void Contracts_are_sealed_records_that_use_no_Core_type()
    {
        var dtos = Codebase.Modules
            .SelectMany(module => module.InfraTypes.Where(type => type.Namespace == $"{module.InfraNamespace}.Contracts"))
            .ToList();

        var notRecords = dtos.Where(dto => !dto.IsSealed || !dto.IsRecord()).Select(dto => dto.FullName);
        var usingCore = dtos.SelectMany(dto => dto.PropertyTypes()
            .Where(type => type.IsFromAModuleCore())
            .Select(type => $"{dto.FullName} uses {type.FullName}"));

        Assert.NotEmpty(dtos);
        Assert.Empty(notRecords);
        Assert.Empty(usingCore);
    }
}
