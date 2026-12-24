using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Cropper.Blazor.Client.Compiler;

public static partial class CodeSnippetsCompiler
{
    public static bool Execute()
    {
        var success = true;
        try
        {
            var currentCode = string.Empty;
            if (File.Exists(Paths.SnippetsFilePath))
            {
                currentCode = File.ReadAllText(Paths.SnippetsFilePath);
            }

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

            List<string> componentNames = [];

            foreach (var entry in Directory.EnumerateFiles(Paths.DocsDirPath, "*.razor", SearchOption.AllDirectories)
                .OrderBy(e => e.Replace("\\", "/"), StringComparer.Ordinal))
            {
                var filename = Path.GetFileName(entry);
                var componentName = Path.GetFileNameWithoutExtension(filename);
                if (!componentName.Contains(Paths.ExampleDiscriminator))
                    continue;
                componentNames.Add(componentName);
                cb.AddLine($"public const string {componentName} = @\"{EscapeComponentSource(entry)}\";\n");
            }

            cb.AddLine("private static string? GetGeneratedCode(string component) => component switch");
            cb.AddLine("{");
            cb.IndentLevel++;
            foreach (string componentName in componentNames)
            {
                cb.AddLine($"nameof({componentName}) => {componentName},");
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

    private static string EscapeComponentSource(string path)
    {
        var source = File.ReadAllText(path, Encoding.UTF8);
        source = EscapeComponentSourceRegex().Replace(source, string.Empty);
        return source.Replace("\"", "\"\"").Trim();
    }

    [GeneratedRegex("@(namespace|layout|page) .+?\n")]
    private static partial Regex EscapeComponentSourceRegex();
}
