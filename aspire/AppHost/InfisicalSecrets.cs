using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace Csiusa.AppHost;

// Rider and `dotnet run` start the AppHost directly, so `infisical run` cannot wrap it without losing the
// debugger. The AppHost calls the Infisical CLI itself instead, with the developer's own login.
internal static class InfisicalSecrets
{
    // Without Infisical (CI, or no login for it) the BFF and the API still start; only signing in does not work.
    private static readonly Dictionary<string, string?> MadeUpSettings = new()
    {
        ["Auth0:Domain"] = "auth0.invalid",
        ["Auth0:Audience"] = "made-up",
        ["Auth0:ClientId"] = "made-up",
        ["Auth0:ClientSecret"] = "made-up",
    };

    // The secrets only reach the AppHost's configuration: WithSecrets passes them on.
    public static async Task AddInfisicalSecretsAsync(this IDistributedApplicationBuilder builder)
    {
        var environment = builder.Configuration["Infisical:Environment"];
        if (string.IsNullOrEmpty(environment))
        {
            builder.Configuration.AddInMemoryCollection(MadeUpSettings.Where(setting => builder.Configuration[setting.Key] is null));
            return;
        }

        using var secrets = JsonDocument.Parse(await ExportAsync(environment, builder.AppHostDirectory));
        builder.Configuration.AddInMemoryCollection(
        [
            .. secrets.RootElement.EnumerateArray().Select(secret => KeyValuePair.Create(
                secret.GetProperty("key").GetString()!.Replace("__", ConfigurationPath.KeyDelimiter, StringComparison.Ordinal),
                secret.GetProperty("value").GetString())),
        ]);
    }

    // Passes on every setting in these sections ("Operations"), or a single one ("Auth0:Domain"). List only what the
    // project may see: a section that is not listed never reaches it.
    public static IResourceBuilder<T> WithSecrets<T>(this IResourceBuilder<T> project, params string[] sections)
        where T : IResourceWithEnvironment
    {
        var settings = sections.SelectMany(section => project.ApplicationBuilder.Configuration.GetSection(section).AsEnumerable());
        foreach (var (key, value) in settings.Where(setting => setting.Value is not null))
        {
            project.WithEnvironment(key.Replace(ConfigurationPath.KeyDelimiter, "__", StringComparison.Ordinal), value);
        }

        return project;
    }

    private static async Task<string> ExportAsync(string environment, string workingDirectory)
    {
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo(
            FindCli(),
            ["secrets-manager", "secrets", "export", "--env", environment, "--format", "json", "--silent"])
        {
            // The CLI finds .infisical.yaml by walking up from here.
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        process.Start();

        // With no input, an expired login fails instead of waiting for an answer nobody can type.
        process.StandardInput.Close();

        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return process.ExitCode != 0
            ? throw new InvalidOperationException(
                $"Infisical could not export the '{environment}' secrets. Run `infisical login` and try again.{Environment.NewLine}{await error}")
            : await output;
    }

    private static string FindCli()
    {
        var fileName = OperatingSystem.IsWindows() ? "infisical.exe" : "infisical";
        return (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(Path.IsPathFullyQualified)
            .Select(directory => Path.Combine(directory, fileName))
            .FirstOrDefault(File.Exists)
            ?? throw new InvalidOperationException(
                "The Infisical CLI is not on the PATH. Install it (https://infisical.com/docs/cli/overview), then restart the IDE or terminal.");
    }
}
