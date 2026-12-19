using System.Text.RegularExpressions;

namespace Csiusa.Architecture.Tests;

// ADR-0008: Infra references its Core and is everything technical. Endpoints translate between DTOs and Core: a
// request DTO becomes a command sent through Wolverine's IMessageBus, a domain object becomes a response DTO, and
// domain types never leave the module through the API. Adding or changing an endpoint updates its request in
// Api/<Module>.http, against {{baseUrl}}, in the same commit.
//   Api/          minimal API endpoints, their Mapperly mappers, and <Module>.http: a request for every endpoint
//   Contracts/    DTOs: API requests and responses
//   DAL/          DbContext, repository implementations, Migrations/
//   <Adapter>/    other technical adapters, one folder each (Operations.Infra/Email/)
//   <Module>Module.cs
public sealed partial class InfraTests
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

    // "Api/<Module>.http, beside the endpoints: a request for every endpoint." Endpoints are read from the source: each
    // Map<Verb> route under the MapGroup before it, a {parameter} standing for any one path segment.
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
                if (kind == "Group")
                {
                    group = route;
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

    [GeneratedRegex("""\.Map(?<kind>Group|Get|Post|Put|Patch|Delete)\(\s*"(?<route>[^"]*)""")]
    private static partial Regex MapCall();

    [GeneratedRegex(@"^(?<verb>GET|POST|PUT|PATCH|DELETE)\s+\{\{baseUrl\}\}(?<path>[^\s?#]*)", RegexOptions.Multiline)]
    private static partial Regex HttpRequestLine();
}
