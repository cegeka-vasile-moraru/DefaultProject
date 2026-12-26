using System.Text.RegularExpressions;

namespace Csiusa.Architecture.Tests;

// ADR-0008: Infra references its Core and is everything technical. Endpoints translate between DTOs and Core: a
// request DTO becomes a command sent through Wolverine's IMessageBus, a domain object becomes a response DTO, and
// domain types never leave the module through the API. Adding or changing an endpoint updates its request in
// Api/<Module>.http, against {{baseUrl}}, in the same commit. Infra is internal but for what another assembly reaches:
// <Module>Module, Contracts/, the DbContext, and each implementation of a Core interface (Wolverine's generated handler
// code constructs both, and cannot construct an internal type), with the options class its constructor takes. What
// implements a <Module>.Contracts interface is internal: only endpoints take one, and the container constructs it.
// The README's "Inside a module" draws the folders.
public sealed partial class InfraTests
{
    public static TheoryData<string> Modules => Codebase.ModuleNames;

    [Theory]
    [MemberData(nameof(Modules))]
    public void Infra_keeps_everything_but_its_Module_and_Infra_classes_in_a_folder(string module)
    {
        var infra = Codebase.Module(module);
        var atRoot = infra.InfraTypes.Where(type => type.Namespace == infra.InfraNamespace).Select(type => type.Name).ToList();

        Assert.Contains($"{module}Module", atRoot);
        Assert.Empty(atRoot.Except([$"{module}Module", $"{module}Infra"]));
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

    // "Infra is internal but for what another assembly reaches." Wolverine generates handler code in the host, and it
    // throws InvalidServiceLocationException for a dependency whose concrete type is internal, so a repository or
    // adapter implementing a Core interface stays public. DAL/Migrations/ is dotnet ef's output, public as generated.
    [Fact]
    public void Infra_types_are_internal_but_for_what_another_assembly_reaches()
    {
        var wrong = Codebase.Modules
            .SelectMany(module => module.InfraTypes
                .Where(type => type.IsPublic
                    && type.Name != $"{module.Name}Module"
                    && type.Namespace != $"{module.InfraNamespace}.Contracts"
                    && type.Namespace != $"{module.InfraNamespace}.DAL.Migrations"
                    && type.BaseType?.FullName != "Microsoft.EntityFrameworkCore.DbContext"
                    && !module.CoreTypes.Any(port => port.IsInterface && port.IsAssignableFrom(type))
                    && !IsTakenByAPublicConstructor(type, module)))
            .Select(type => type.FullName);

        Assert.Empty(wrong);
    }

    // A public constructor cannot take IOptions<T> of an internal T.
    private static bool IsTakenByAPublicConstructor(Type options, AppModule module) =>
        options.Name.EndsWith("Options", StringComparison.Ordinal)
        && module.InfraTypes
            .Where(type => type.IsPublic)
            .SelectMany(type => type.GetConstructors())
            .SelectMany(constructor => constructor.GetParameters())
            .Any(parameter => parameter.ParameterType.GetGenericArguments().Contains(options));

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

    // "Api/<Module>.http, beside the endpoints: a request for every endpoint." Endpoints are read from the source: each
    // Map<Verb> route under the MapGroup before it, a {parameter} standing for any one path segment. Booking's
    // MapManageGroup (ManageRoutes) puts its own prefix in front.
    [Fact]
    public void Every_endpoint_has_a_request_in_its_module_s_http_file()
    {
        var endpoints = Codebase.Modules.SelectMany(module => Endpoints(module.Name)).ToList();

        var missing = endpoints
            .Where(endpoint => !Requests(endpoint.Module)
                .Any(request => request.Verb == endpoint.Verb && RouteMatcher(endpoint.Route).IsMatch(request.Path)))
            .Select(endpoint => $"{endpoint.Module}.http: no {endpoint.Verb} {endpoint.Route}");

        Assert.NotEmpty(endpoints);
        Assert.Empty(missing);
    }

    private static string InfraFolder(string module) => Path.Combine(Codebase.Src, "Modules", module, $"{module}.Infra");

    private static IEnumerable<(string Module, string Verb, string Route)> Endpoints(string module)
    {
        var api = Path.Combine(InfraFolder(module), "Api");
        if (!Directory.Exists(api))
        {
            yield break;
        }

        foreach (var file in Codebase.SourceFiles(api))
        {
            var group = "";
            foreach (Match map in MapCall().Matches(File.ReadAllText(file)))
            {
                var (kind, route) = (map.Groups["kind"].Value, map.Groups["route"].Value);
                if (kind.EndsWith("Group", StringComparison.Ordinal))
                {
                    group = kind == "ManageGroup" ? "/organizations/{organizationId:guid}/manage" + route : route;
                    continue;
                }

                yield return (module, kind.ToUpperInvariant(), Normalize(group + route));
            }
        }
    }

    private static IEnumerable<(string Verb, string Path)> Requests(string module)
    {
        var file = Path.Combine(InfraFolder(module), "Api", $"{module}.http");
        return File.Exists(file)
            ? HttpRequestLine().Matches(File.ReadAllText(file))
                .Select(request => (request.Groups["verb"].Value, Normalize(request.Groups["path"].Value)))
            : [];
    }

    // "/bookings/" and "/bookings" are the same route.
    private static string Normalize(string path) => "/" + path.Trim('/');

    private static Regex RouteMatcher(string route) => new(
        "^" + string.Join('/', route.Split('/')
            .Select(segment => segment.StartsWith('{') ? @"[^/]+" : Regex.Escape(segment))) + "$");

    [GeneratedRegex("""\.Map(?<kind>Group|ManageGroup|Get|Post|Put|Patch|Delete)\(\s*"(?<route>[^"]*)""")]
    private static partial Regex MapCall();

    [GeneratedRegex(@"^(?<verb>GET|POST|PUT|PATCH|DELETE)\s+\{\{baseUrl\}\}(?<path>[^\s?#]*)", RegexOptions.Multiline)]
    private static partial Regex HttpRequestLine();
}
