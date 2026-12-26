using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Csiusa.ServiceDefaults;

// A request's span is named after its route, so every call the BFF forwards would be "GET /api/{**catch-all}".
// Such a span gets the path instead, with ids as {id}: backends group spans by name, and an id would make each
// name unique. The full path stays in the url.path tag.
internal static class CatchAllSpanName
{
    public static void Replace(Activity span, HttpResponse response)
    {
        if (response.HttpContext.GetEndpoint() is not RouteEndpoint endpoint
            || !endpoint.RoutePattern.Parameters.Any(parameter => parameter.IsCatchAll))
        {
            return;
        }

        HttpRequest request = response.HttpContext.Request;
        IEnumerable<string> segments = request.Path.ToString().Split('/')
            .Select(segment => Guid.TryParse(segment, out _) ? "{id}" : segment);
        span.DisplayName = $"{request.Method} {string.Join('/', segments)}";
    }
}
