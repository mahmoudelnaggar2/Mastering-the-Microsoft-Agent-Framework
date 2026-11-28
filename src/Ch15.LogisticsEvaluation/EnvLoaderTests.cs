using System.Reflection;
using System.Text.Json;
using MasteringAgentFramework.Shared;
using Microsoft.Extensions.Configuration.UserSecrets;

namespace MasteringAgentFramework.Ch15.LogisticsEvaluation;

[TestClass]
[DoNotParallelize]
public sealed class EnvLoaderTests
{
    [TestMethod]
    public void LoadsUserSecretsAndAppliesHigherPrioritySources()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"env-loader-{Guid.NewGuid():N}");
        string appData = Path.Combine(directory, "appdata");
        string secretsId = typeof(EnvLoader).Assembly.GetCustomAttribute<UserSecretsIdAttribute>()!.UserSecretsId;
        string secretsDirectory = Path.Combine(appData, "Microsoft", "UserSecrets", secretsId);
        string prefix = $"ENV_LOADER_TEST_{Guid.NewGuid():N}".ToUpperInvariant();
        string secret = $"{prefix}_SECRET";
        string fromEnvFile = $"{prefix}_FILE";
        string processVariable = $"{prefix}_PROCESS";
        string? previousAppData = Environment.GetEnvironmentVariable("APPDATA");

        Directory.CreateDirectory(secretsDirectory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "appsettings.json"),
                JsonSerializer.Serialize(new Dictionary<string, string> { [secret] = "app" }));
            File.WriteAllText(Path.Combine(secretsDirectory, "secrets.json"),
                JsonSerializer.Serialize(new Dictionary<string, string>
                {
                    [secret] = "secret",
                    [fromEnvFile] = "secret",
                    [processVariable] = "secret"
                }));
            File.WriteAllText(Path.Combine(directory, ".env"),
                $"{fromEnvFile}=file\n{processVariable}=file\n");

            Environment.SetEnvironmentVariable("APPDATA", appData);
            Environment.SetEnvironmentVariable(processVariable, "process");
            EnvLoader.LoadRepoRootEnv(directory);

            Assert.AreEqual("secret", Environment.GetEnvironmentVariable(secret));
            Assert.AreEqual("file", Environment.GetEnvironmentVariable(fromEnvFile));
            Assert.AreEqual("process", Environment.GetEnvironmentVariable(processVariable));
        }
        finally
        {
            Environment.SetEnvironmentVariable("APPDATA", previousAppData);
            foreach (string key in new[] { secret, fromEnvFile, processVariable })
            {
                Environment.SetEnvironmentVariable(key, null);
            }

            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void LoadsSettingsWithProcessEnvironmentTakingPrecedence()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"env-loader-{Guid.NewGuid():N}");
        string prefix = $"ENV_LOADER_TEST_{Guid.NewGuid():N}".ToUpperInvariant();
        string appOnly = $"{prefix}_APP";
        string environmentSpecific = $"{prefix}_SPECIFIC";
        string fromEnvFile = $"{prefix}_FILE";
        string processVariable = $"{prefix}_PROCESS";
        string nested = $"{prefix}_NESTED";
        string? previousEnvironment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "appsettings.json"),
                JsonSerializer.Serialize(new Dictionary<string, object>
                {
                    [appOnly] = "app",
                    [environmentSpecific] = "base",
                    [fromEnvFile] = "app",
                    [processVariable] = "app",
                    [nested] = new Dictionary<string, string> { ["Value"] = "nested" }
                }));
            File.WriteAllText(Path.Combine(directory, "appsettings.QaTest.json"),
                JsonSerializer.Serialize(new Dictionary<string, string>
                {
                    [environmentSpecific] = "environment",
                    [fromEnvFile] = "environment"
                }));
            File.WriteAllText(Path.Combine(directory, ".env"),
                $"# comment\ninvalid line\n{fromEnvFile}=\"file\"\n{processVariable}=file\n");

            Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", "QaTest");
            Environment.SetEnvironmentVariable(processVariable, "process");
            EnvLoader.LoadRepoRootEnv(directory);

            Assert.AreEqual("app", Environment.GetEnvironmentVariable(appOnly));
            Assert.AreEqual("environment", Environment.GetEnvironmentVariable(environmentSpecific));
            Assert.AreEqual("file", Environment.GetEnvironmentVariable(fromEnvFile));
            Assert.AreEqual("process", Environment.GetEnvironmentVariable(processVariable));
            Assert.AreEqual("nested", Environment.GetEnvironmentVariable($"{nested}__Value"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", previousEnvironment);
            foreach (string key in new[] { appOnly, environmentSpecific, fromEnvFile, processVariable, $"{nested}__Value" })
            {
                Environment.SetEnvironmentVariable(key, null);
            }

            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void LoadsAppSettingsWhenEnvFileIsMissing()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"env-loader-{Guid.NewGuid():N}");
        string key = $"ENV_LOADER_TEST_{Guid.NewGuid():N}".ToUpperInvariant();
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "appsettings.json"),
                JsonSerializer.Serialize(new Dictionary<string, string> { [key] = "app" }));

            EnvLoader.LoadRepoRootEnv(directory);

            Assert.AreEqual("app", Environment.GetEnvironmentVariable(key));
        }
        finally
        {
            Environment.SetEnvironmentVariable(key, null);
            Directory.Delete(directory, recursive: true);
        }
    }
}
