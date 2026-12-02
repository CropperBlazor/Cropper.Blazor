using System.Diagnostics;
using Xunit;

namespace Cropper.Blazor.SuperLinter;

internal static class SuperLinterRunner
{
    public static void RunSuperLinter(string linterName, string includeRegex, bool validateAllCodebase = false)
    {
        string solutionRoot = FindSolutionRoot();
        string gitRepositoryRoot = FindGitRepositoryRoot(solutionRoot);
        bool hasGitHubToken = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GITHUB_TOKEN"));

        List<string> args =
        [
            "run --rm",
            "-e RUN_LOCAL=true",
            "-e GITHUB_WORKSPACE=/github/workspace",
        ];

        if (hasGitHubToken)
        {
            // Inherit GITHUB_TOKEN from the host environment (e.g. GitHub Actions secrets.GITHUB_TOKEN)
            // without embedding the secret value in the command line or test failure logs.
            args.Add("-e GITHUB_TOKEN");
        }
        else
        {
            // Avoid sending a dummy token to api.github.com (which causes 401 Unauthorized in Zizmor online audits).
            args.Add("-e ZIZMOR_OFFLINE=true");
        }

        string defaultBranch = Environment.GetEnvironmentVariable("SUPER_LINTER_DEFAULT_BRANCH")
            ?? Environment.GetEnvironmentVariable("GITHUB_BASE_REF")
            ?? "dev";
        string fromRef = Environment.GetEnvironmentVariable("SUPER_LINTER_FROM_REF") ?? "HEAD~1";
        string toRef = Environment.GetEnvironmentVariable("SUPER_LINTER_TO_REF") ?? "HEAD";
        string? validateAllEnv = Environment.GetEnvironmentVariable("SUPER_LINTER_VALIDATE_ALL_CODEBASE");
        bool effectiveValidateAll = string.Equals(validateAllEnv, "true", StringComparison.OrdinalIgnoreCase)
            || (string.IsNullOrWhiteSpace(validateAllEnv) && validateAllCodebase);

        args.AddRange(
        [
            $"-e DEFAULT_BRANCH={defaultBranch}",
            $"-e FROM_REF={fromRef}",
            $"-e TO_REF={toRef}",
            $"-e OUTPUT_FOLDER=Reports/{linterName}",
            "-e OUTPUT_DETAILS=detailed",
            "-e LOG_LEVEL=WARN",
            $"-e VALIDATE_ALL_CODEBASE={effectiveValidateAll.ToString().ToLowerInvariant()}",
            $"-e VALIDATE_{linterName}=true",
            "-e FILTER_REGEX_EXCLUDE=\"(\\W|^)(obj/|bin/|node_modules/|TestResults/|Reports/|examples/|webpack\\.config\\.js)|(\\W|^).*([.]min[.]css)($)|(\\W|^).*([.]min[.]js)($)\"",
            $"-e FILTER_REGEX_INCLUDE=\"{includeRegex}\"",
            "-e LINTER_RULES_PATH=.github/linters",
            "-e JSCPD_CONFIG_FILE=\".jscpd.json\"",
            "-e HTML_FILE_NAME=\".htmlhintrc\"",
            "-e CSS_FILE_NAME=\".stylelintrc.json\"",
            "-e GITHUB_ACTIONS_ZIZMOR_CONFIG_FILE=\".zizmor.yaml\"",
            "-e YAML_CONFIG_FILE=\".yaml-lint.yml\"",
            $"-v \"{gitRepositoryRoot}:/github/workspace\"",
            "ghcr.io/super-linter/super-linter:v9.0.0"
        ]);

        string dockerArguments = string.Join(' ', args);

        CommandResult dockerVersion = Run("docker", "--version", solutionRoot);
        Assert.True(dockerVersion.ExitCode == 0, $"Docker is required for the Super-Linter test. Output:{Environment.NewLine}{dockerVersion.Output}");

        CommandResult result = Run("docker", dockerArguments, solutionRoot);
        Assert.True(result.ExitCode == 0, $"Super-Linter {linterName} failed or Docker Desktop is not running. Command: docker {dockerArguments}{Environment.NewLine}{result.Output}");
    }

    private static CommandResult Run(string fileName, string arguments, string workingDirectory)
    {
        ProcessStartInfo startInfo = new()
        {
            FileName = fileName,
            Arguments = arguments,
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException($"Could not start {fileName}.");
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        Task.WaitAll(outputTask, errorTask);

        return new CommandResult(process.ExitCode, outputTask.Result + errorTask.Result);
    }

    private static string FindSolutionRoot()
    {
        DirectoryInfo directory = new(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Cropper.Blazor.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent!;
        }

        throw new DirectoryNotFoundException("Could not find Cropper.Blazor.sln from the test output directory.");
    }

    private static string FindGitRepositoryRoot(string startDirectory)
    {
        DirectoryInfo directory = new(startDirectory);

        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, ".git")))
            {
                return directory.FullName;
            }

            directory = directory.Parent!;
        }

        throw new DirectoryNotFoundException("Could not find .git from the solution directory.");
    }

    private sealed record CommandResult(int ExitCode, string Output);
}

public sealed class SuperLinterSecurityTests
{
    [Fact]
    public void SuperLinter_Checkov_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("CHECKOV", "/github/workspace/.*");
    }

    [Fact]
    public void SuperLinter_Gitleaks_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("GITLEAKS", "/github/workspace/.*");
    }

    [Fact]
    public void SuperLinter_GitHubActionsZizmor_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("GITHUB_ACTIONS_ZIZMOR", "/github/workspace/.github/.*");
    }
}

public sealed class SuperLinterDotNetTests
{
    [Fact]
    public void SuperLinter_CSharp_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("CSHARP", "/github/workspace/src/Cropper.Blazor/.*");
    }

    [Fact]
    public void SuperLinter_DotNetSolutionFormatWhitespace_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("DOTNET_SLN_FORMAT_WHITESPACE", "/github/workspace/src/Cropper.Blazor/.*");
    }

    [Fact]
    public void SuperLinter_EditorConfig_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("EDITORCONFIG", "/github/workspace/.*", validateAllCodebase: true);
    }

    [Fact(Skip = "Disabled to match .github/workflows/ci.yml: super-linter bundled .NET SDK cannot restore net10.0/net11.0 projects.")]
    public void SuperLinter_DotNetFormatStyle_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("DOTNET_SLN_FORMAT_STYLE", "/github/workspace/src/Cropper.Blazor/.*");
    }

    [Fact(Skip = "Disabled to match .github/workflows/ci.yml: super-linter bundled .NET SDK cannot restore net10.0/net11.0 projects.")]
    public void SuperLinter_DotNetFormatAnalyzers_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("DOTNET_SLN_FORMAT_ANALYZERS", "/github/workspace/src/Cropper.Blazor/.*");
    }
}

public sealed class SuperLinterWebAndConfigTests
{
    [Fact]
    public void SuperLinter_GitHubActions_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("GITHUB_ACTIONS", "/github/workspace/.github/.*");
    }

    [Fact]
    public void SuperLinter_Html_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("HTML", "/github/workspace/src/Cropper.Blazor/Client/.*");
    }

    [Fact]
    public void SuperLinter_Css_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("CSS", "/github/workspace/src/Cropper.Blazor/Client/.*|/github/workspace/src/Cropper.Blazor/Cropper.Blazor/.*");
    }

    [Fact]
    public void SuperLinter_GitMergeConflictMarkers_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("GIT_MERGE_CONFLICT_MARKERS", "/github/workspace/.*");
    }

    [Fact]
    public void SuperLinter_Jscpd_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("JSCPD", "/github/workspace/src/Cropper.Blazor/Cropper.Blazor/.*");
    }

    [Fact]
    public void SuperLinter_JavaScriptEs_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("JAVASCRIPT_ES", "/github/workspace/src/Cropper.Blazor/Cropper.Blazor/.*");
    }

    [Fact]
    public void SuperLinter_Json_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("JSON", "/github/workspace/.*[.]json$");
    }

    [Fact]
    public void SuperLinter_Yaml_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("YAML", "/github/workspace/.github/.*");
    }
}

public sealed class SuperLinterPreCommitTests
{
    [Fact]
    public void SuperLinter_PreCommit_PassesLocally()
    {
        SuperLinterRunner.RunSuperLinter("PRE_COMMIT", "/github/workspace/.*", validateAllCodebase: true);
    }
}
