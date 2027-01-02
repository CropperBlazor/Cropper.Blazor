using System.Diagnostics;

namespace Cropper.Blazor.IntegrationTests;

internal static class ExampleProjectBuildCache
{
    private static readonly object BuildLock = new();
    private static readonly HashSet<string> BuiltTargets = new(StringComparer.OrdinalIgnoreCase);

    public static void EnsureBuilt(string projectPath, string targetFramework, string workingDirectory)
    {
        string normalizedPath = Path.GetFullPath(projectPath);
        string key = $"{normalizedPath}|{targetFramework}";

        lock (BuildLock)
        {
            if (BuiltTargets.Contains(key))
            {
                return;
            }

            if (IsSkipBuildEnabled())
            {
                string projectDir = Path.GetDirectoryName(normalizedPath)!;
                string projectName = Path.GetFileNameWithoutExtension(normalizedPath);
                string assemblyPath = Path.Combine(projectDir, "bin", "Debug", targetFramework, $"{projectName}.dll");
                if (File.Exists(assemblyPath))
                {
                    BuiltTargets.Add(key);
                    return;
                }
            }

            ProcessStartInfo buildInfo = new("dotnet")
            {
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            buildInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
            buildInfo.ArgumentList.Add("build");
            buildInfo.ArgumentList.Add(normalizedPath);
            buildInfo.ArgumentList.Add("-f");
            buildInfo.ArgumentList.Add(targetFramework);
            buildInfo.ArgumentList.Add("-c");
            buildInfo.ArgumentList.Add("Debug");
            buildInfo.ArgumentList.Add("-m:1");
            buildInfo.ArgumentList.Add("/nodeReuse:false");

            using Process process = Process.Start(buildInfo)
                ?? throw new InvalidOperationException($"Could not start dotnet build for {normalizedPath} ({targetFramework}).");

            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"Failed to build {normalizedPath} ({targetFramework}).{Environment.NewLine}{stdout}{Environment.NewLine}{stderr}");
            }

            BuiltTargets.Add(key);
        }
    }

    private static bool IsSkipBuildEnabled()
    {
        string? value = Environment.GetEnvironmentVariable("CROPPER_BLAZOR_TEST_SKIP_BUILD");
        return string.Equals(value, "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase);
    }
}

