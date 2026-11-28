using Microsoft.Extensions.Configuration;

namespace MasteringAgentFramework.Shared;

public static class EnvLoader
{
    public static void LoadRepoRootEnv(string? repoRoot = null)
    {
        string root = repoRoot ?? FindRepoRoot();
        string envPath = Path.Combine(root, ".env");
        string? environmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");

        ConfigurationBuilder builder = new();
        AddAppSettings(builder, root, environmentName);
        if (!string.Equals(Path.GetFullPath(root), Path.GetFullPath(AppContext.BaseDirectory),
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
        {
            AddAppSettings(builder, AppContext.BaseDirectory, environmentName);
        }

        builder.AddUserSecrets(typeof(EnvLoader).Assembly, optional: true);
        builder.AddInMemoryCollection(ReadEnvFile(envPath).ToArray());

        IConfigurationRoot defaults = builder.Build();
        using IDisposable defaultsLifetime = (IDisposable)defaults;
        string[] keys = defaults.AsEnumerable()
            .Where(pair => pair.Value is not null)
            .Select(pair => pair.Key)
            .ToArray();

        builder.AddEnvironmentVariables();
        IConfigurationRoot configuration = builder.Build();
        using IDisposable configurationLifetime = (IDisposable)configuration;
        foreach (string key in keys)
        {
            Environment.SetEnvironmentVariable(key.Replace(":", "__"), configuration[key]);
        }
    }

    private static void AddAppSettings(ConfigurationBuilder builder, string directory, string? environmentName)
    {
        builder.AddJsonFile(Path.Combine(directory, "appsettings.json"), optional: true);
        if (!string.IsNullOrWhiteSpace(environmentName))
        {
            builder.AddJsonFile(Path.Combine(directory, $"appsettings.{environmentName}.json"), optional: true);
        }
    }

    private static IEnumerable<KeyValuePair<string, string?>> ReadEnvFile(string path)
    {
        if (!File.Exists(path))
        {
            yield break;
        }

        foreach (string line in File.ReadLines(path))
        {
            string trimmed = line.Trim();
            if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith('#'))
            {
                continue;
            }

            int separator = trimmed.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            string key = trimmed[..separator].Trim().Replace("__", ":");
            string value = trimmed[(separator + 1)..].Trim().Trim('"');
            yield return new KeyValuePair<string, string?>(key, value);
        }
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);

        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "MasteringAgentFramework.sln")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
