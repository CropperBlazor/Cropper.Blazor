using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Cropper.Blazor.Client.Compiler;

public static class CodeSnippetsCompiler
{
    public static bool Execute()
    {
        var success = true;
        try
        {
            var currentCode = File.Exists(Paths.SnippetsFilePath)
                ? File.ReadAllText(Paths.SnippetsFilePath)
                : string.Empty;

            var cb = new CodeBuilder();
            cb.AddHeader();
            cb.AddLine("#nullable enable");
            cb.AddLine();
            cb.AddLine("namespace Cropper.Blazor.Client.Models");
            cb.AddLine("{");
            cb.IndentLevel++;
            cb.AddLine("public static partial class Snippets");
            cb.AddLine("{");
            cb.IndentLevel++;

            List<(string Name, ExampleSourceSections Sections)> components = [];

            foreach (var entry in Directory.EnumerateFiles(Paths.DocsDirPath, "*.razor", SearchOption.AllDirectories)
                .OrderBy(e => e.Replace("\\", "/"), StringComparer.Ordinal))
            {
                var filename = Path.GetFileName(entry);
                var componentName = Path.GetFileNameWithoutExtension(filename);
                if (!componentName.Contains(Paths.ExampleDiscriminator, StringComparison.Ordinal))
                {
                    continue;
                }

                ExampleSourceSections sections = ExampleSourceParts.ParseFile(entry);
                components.Add((componentName, sections));

                cb.AddLine($"public const string {componentName} = @\"{EscapeVerbatim(sections.FullSource)}\";\n");
                cb.AddLine($"private const string {componentName}_Razor = @\"{EscapeVerbatim(sections.RazorMarkup)}\";\n");

                if (!string.IsNullOrWhiteSpace(sections.CSharpCode))
                {
                    cb.AddLine($"private const string {componentName}_CSharp = @\"{EscapeVerbatim(sections.CSharpCode)}\";\n");
                }

                if (!string.IsNullOrWhiteSpace(sections.CssStyles))
                {
                    cb.AddLine($"private const string {componentName}_Css = @\"{EscapeVerbatim(sections.CssStyles)}\";\n");
                }

                if (!string.IsNullOrWhiteSpace(sections.ScopedCssStyles))
                {
                    cb.AddLine($"private const string {componentName}_ScopedCss = @\"{EscapeVerbatim(sections.ScopedCssStyles)}\";\n");
                }

                if (!string.IsNullOrWhiteSpace(sections.ThemeVariablesCss))
                {
                    cb.AddLine($"private const string {componentName}_ThemeVars = @\"{EscapeVerbatim(sections.ThemeVariablesCss)}\";\n");
                }
            }

            cb.AddLine("private static string? GetGeneratedCode(string component, string? tab = null) => (component, tab) switch");
            cb.AddLine("{");
            cb.IndentLevel++;
            foreach ((string name, ExampleSourceSections sections) in components)
            {
                cb.AddLine($"(nameof({name}), \"razor\") => {name}_Razor,");
                if (!string.IsNullOrWhiteSpace(sections.CSharpCode))
                {
                    cb.AddLine($"(nameof({name}), \"csharp\") => {name}_CSharp,");
                }

                if (!string.IsNullOrWhiteSpace(sections.CssStyles))
                {
                    cb.AddLine($"(nameof({name}), \"css\") => {name}_Css,");
                }

                if (!string.IsNullOrWhiteSpace(sections.ScopedCssStyles))
                {
                    cb.AddLine($"(nameof({name}), \"scoped-css\") => {name}_ScopedCss,");
                }

                if (!string.IsNullOrWhiteSpace(sections.ThemeVariablesCss))
                {
                    cb.AddLine($"(nameof({name}), \"theme-vars\") => {name}_ThemeVars,");
                }

                cb.AddLine($"(nameof({name}), _) => {name},");
            }

            cb.AddLine("_ => null");
            cb.IndentLevel--;
            cb.AddLine("};");

            cb.IndentLevel--;
            cb.AddLine("}");
            cb.IndentLevel--;
            cb.AddLine("}");

            if (currentCode != cb.ToString())
            {
                File.WriteAllText(Paths.SnippetsFilePath, cb.ToString());
            }
        }
        catch (Exception e)
        {
            Console.WriteLine($"Error generating {Paths.SnippetsFilePath} : {e.Message}");
            success = false;
        }

        return success;
    }

    private static string EscapeVerbatim(string value) =>
        value.Replace("\"", "\"\"").Trim();
}
