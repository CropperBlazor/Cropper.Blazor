using System.Diagnostics;
using Xunit;

[assembly: CollectionBehavior(CollectionBehavior.CollectionPerClass)]

namespace Cropper.Blazor.LintTests;

internal static class NativeLinterRunner
{
    private static readonly string NpmCmd = OperatingSystem.IsWindows() ? "npm.cmd" : "npm";
    private static readonly string NpxCmd = OperatingSystem.IsWindows() ? "npx.cmd" : "npx";

    public static void RunNpm(string arguments, string workingDirectory)
    {
        CommandResult result = Run(NpmCmd, arguments, workingDirectory);
        Assert.True(result.ExitCode == 0, $"Command `{NpmCmd} {arguments}` failed in `{workingDirectory}`.{Environment.NewLine}{result.Output}");
    }

    public static void RunNpx(string arguments, string workingDirectory)
    {
        CommandResult result = Run(NpxCmd, arguments, workingDirectory);
        Assert.True(result.ExitCode == 0, $"Command `{NpxCmd} {arguments}` failed in `{workingDirectory}`.{Environment.NewLine}{result.Output}");
    }

    public static void RunNode(string arguments, string workingDirectory)
    {
        CommandResult result = Run("node", arguments, workingDirectory);
        Assert.True(result.ExitCode == 0, $"Command `node {arguments}` failed in `{workingDirectory}`.{Environment.NewLine}{result.Output}");
    }

    public static void RunDotNet(string arguments, string workingDirectory)
    {
        CommandResult result = Run("dotnet", arguments, workingDirectory);
        Assert.True(result.ExitCode == 0, $"Command `dotnet {arguments}` failed in `{workingDirectory}`.{Environment.NewLine}{result.Output}");
    }

    public static string FindSolutionRoot()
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

    public static string FindGitRepositoryRoot()
    {
        DirectoryInfo directory = new(FindSolutionRoot());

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

    private static CommandResult Run(string fileName, string arguments, string workingDirectory)
    {
        bool useCmdWrapper = OperatingSystem.IsWindows() && fileName.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase);
        ProcessStartInfo startInfo = new()
        {
            FileName = useCmdWrapper ? "cmd.exe" : fileName,
            Arguments = useCmdWrapper ? $"/c {fileName} {arguments}" : arguments,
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

    private sealed record CommandResult(int ExitCode, string Output);
}

public sealed class DotNetFormatLintTests
{
    [Fact]
    public void DotNet_WhitespaceFormat_And_UnusedUsings_PassLocally()
    {
        string solutionRoot = NativeLinterRunner.FindSolutionRoot();
        NativeLinterRunner.RunDotNet("format whitespace Cropper.Blazor.sln --verify-no-changes --no-restore", solutionRoot);
        NativeLinterRunner.RunDotNet("format style Cropper.Blazor.sln --diagnostics IDE0005 --verify-no-changes --no-restore", solutionRoot);
    }
}

public sealed class EditorConfigLintTests
{
    [Fact]
    public void EditorConfig_Checker_PassesLocally()
    {
        string repoRoot = NativeLinterRunner.FindGitRepositoryRoot();
        NativeLinterRunner.RunNpx(
            "--yes editorconfig-checker -exclude \"(^|/|\\\\)(\\.vs|\\.idea|node_modules|bin|obj|TestResults|Reports|coverage|examples|\\.git)(/|\\\\)|\\.cs$|\\.min\\.(js|css)$|\\.generated\\.cs$|ExampleCode\\.html$|Cropper\\.Blazor\\.Client\\.css$|package-lock\\.json$\"",
            repoRoot);
    }
}

public sealed class EsLintAndTypeCheckTests
{
    [Fact]
    public void EsLint_NpmLockfile_And_TypeCheck_PassLocally()
    {
        string solutionRoot = NativeLinterRunner.FindSolutionRoot();
        string libRoot = Path.Combine(solutionRoot, "Cropper.Blazor");
        string testsRoot = Path.Combine(solutionRoot, "Cropper.Blazor.Tests");

        NativeLinterRunner.RunNpm("install --package-lock-only --dry-run --no-audit --no-fund", libRoot);
        NativeLinterRunner.RunNpm("run lint", libRoot);
        NativeLinterRunner.RunNpx("tsc --noEmit", libRoot);
        NativeLinterRunner.RunNpx("tsc --noEmit", testsRoot);
    }
}

public sealed class StylelintTests
{
    [Fact]
    public void Stylelint_CssAndScss_PassLocally()
    {
        string repoRoot = NativeLinterRunner.FindGitRepositoryRoot();
        NativeLinterRunner.RunNpx(
            "--yes -p stylelint -p stylelint-config-standard -p stylelint-config-standard-scss -- node .github/linters/run-stylelint.cjs",
            repoRoot);
    }
}

public sealed class HtmlHintTests
{
    [Fact]
    public void HtmlHint_PassesLocally()
    {
        string repoRoot = NativeLinterRunner.FindGitRepositoryRoot();
        NativeLinterRunner.RunNpx(
            "--yes htmlhint --config .github/linters/.htmlhintrc \"src/Cropper.Blazor/Client/wwwroot/*.html\"",
            repoRoot);
    }
}

public sealed class JscpdTests
{
    [Fact]
    public void Jscpd_PassesLocally()
    {
        string repoRoot = NativeLinterRunner.FindGitRepositoryRoot();
        NativeLinterRunner.RunNpx(
            "--yes jscpd --config .github/linters/.jscpd.json src/Cropper.Blazor/Cropper.Blazor",
            repoRoot);
    }
}

public sealed class JsonAndConflictsLintTests
{
    [Fact]
    public void Json_And_GitMergeConflictMarkers_PassLocally()
    {
        NativeLinterRunner.RunNode(".github/linters/check-json-and-conflicts.cjs", NativeLinterRunner.FindGitRepositoryRoot());
    }
}

public sealed class GitHubWorkflowsLintTests
{
    [Fact]
    public void GitHubWorkflows_And_Yaml_PassLocally()
    {
        NativeLinterRunner.RunNode(".github/linters/check-workflows.cjs", NativeLinterRunner.FindGitRepositoryRoot());
    }
}
