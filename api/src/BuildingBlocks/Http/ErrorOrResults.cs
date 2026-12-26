using ErrorOr;
using Microsoft.AspNetCore.Http;

namespace Csiusa.Http;

// One mapping from a use case's expected failures to HTTP, shared by every module's endpoints (ADR-0005).
public static class ErrorOrResults
{
    // Validation errors become one 400 listing every failed rule, keyed by error code.
    // Any other error wins over validation errors and becomes a ProblemDetails with its own status, its code and its
    // metadata.
    public static IResult ToProblem(this IReadOnlyList<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (errors.Count == 0)
        {
            throw new ArgumentException("An error result must carry at least one error.", nameof(errors));
        }

        if (errors.All(e => e.Type == ErrorType.Validation))
        {
            return Results.ValidationProblem(errors
                .GroupBy(e => e.Code, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray(), StringComparer.Ordinal));
        }

        var error = errors.First(e => e.Type != ErrorType.Validation);
        var extensions = new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = error.Code };
        foreach (var (key, value) in error.Metadata ?? [])
        {
            extensions[key] = value;
        }

        return Results.Problem(
            detail: error.Description,
            statusCode: StatusCodeFor(error.Type),
            extensions: extensions);
    }

    private static int StatusCodeFor(ErrorType type) => type switch
    {
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError,
    };
}
