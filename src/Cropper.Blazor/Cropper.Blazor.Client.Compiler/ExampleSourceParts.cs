using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Cropper.Blazor.Client.Compiler;

public sealed record ExampleSourceSections(
    string FullSource,
    string RazorMarkup,
    string CSharpCode,
    string CssStyles,
    string ScopedCssStyles,
    string ThemeVariablesCss);

public static partial class ExampleSourceParts
{
    private static readonly IReadOnlyDictionary<string, (string Light, string Dark)> MudPaletteTokenFallbacks =
        new Dictionary<string, (string Light, string Dark)>(StringComparer.OrdinalIgnoreCase)
        {
            ["--mud-palette-primary"] = ("#594ae2", "#776be7"),
            ["--mud-palette-primary-darken"] = ("#3e2fd4", "#5c4ee0"),
            ["--mud-palette-primary-lighten"] = ("#7467e8", "#9389ed"),
            ["--mud-palette-primary-text"] = ("#ffffff", "#ffffff"),
            ["--mud-palette-primary-hover"] = ("rgba(89, 74, 226, 0.06)", "rgba(119, 107, 231, 0.12)"),
            ["--mud-palette-secondary"] = ("#ff4081", "#ff6699"),
            ["--mud-palette-secondary-darken"] = ("#f50057", "#ff3377"),
            ["--mud-palette-secondary-text"] = ("#ffffff", "#ffffff"),
            ["--mud-palette-tertiary"] = ("#1ec8a5", "#2adbb7"),
            ["--mud-palette-info"] = ("#2196f3", "#4dabf5"),
            ["--mud-palette-success"] = ("#00c853", "#26d96e"),
            ["--mud-palette-success-text"] = ("#ffffff", "#ffffff"),
            ["--mud-palette-warning"] = ("#ff9800", "#ffa726"),
            ["--mud-palette-error"] = ("#f44336", "#f6685e"),
            ["--mud-palette-surface"] = ("#ffffff", "#1e1e2d"),
            ["--mud-palette-background"] = ("#ffffff", "#151521"),
            ["--mud-palette-background-gray"] = ("#f5f5f7", "#151521"),
            ["--mud-palette-gray-light"] = ("#e8e8ee", "#27273a"),
            ["--mud-palette-gray-lighter"] = ("#f4f4f8", "#202030"),
            ["--mud-palette-lines-default"] = ("rgba(0, 0, 0, 0.12)", "rgba(255, 255, 255, 0.12)"),
            ["--mud-palette-lines-inputs"] = ("rgba(0, 0, 0, 0.28)", "rgba(255, 255, 255, 0.28)"),
            ["--mud-palette-divider"] = ("rgba(0, 0, 0, 0.12)", "rgba(255, 255, 255, 0.12)"),
            ["--mud-palette-text-primary"] = ("#24242e", "rgba(255, 255, 255, 0.88)"),
            ["--mud-palette-text-secondary"] = ("rgba(0, 0, 0, 0.60)", "rgba(255, 255, 255, 0.60)"),
            ["--mud-palette-text-disabled"] = ("rgba(0, 0, 0, 0.38)", "rgba(255, 255, 255, 0.38)"),
            ["--mud-palette-action-default"] = ("rgba(0, 0, 0, 0.54)", "rgba(255, 255, 255, 0.70)"),
            ["--mud-palette-action-default-hover"] = ("rgba(0, 0, 0, 0.06)", "rgba(255, 255, 255, 0.08)"),
        };

    public static ExampleSourceSections ParseFile(string path)
    {
        string raw = File.ReadAllText(path, Encoding.UTF8);
        string stripped = StripDirectiveLinesRegex().Replace(raw, string.Empty);
        stripped = DocsFrameTagRegex().Replace(stripped, string.Empty).Trim();

        (string withoutCode, string csharpCode) = ExtractCodeBlock(stripped);
        (string razorOnly, string cssStyles) = ExtractStyleBlocks(withoutCode);

        string scopedCss = BuildScopedCss(cssStyles);
        string themeVarsCss = BuildThemeVariablesCss(cssStyles, razorOnly);

        return new ExampleSourceSections(
            FullSource: stripped,
            RazorMarkup: CollapseBlankLines(razorOnly),
            CSharpCode: csharpCode,
            CssStyles: cssStyles,
            ScopedCssStyles: scopedCss,
            ThemeVariablesCss: themeVarsCss);
    }

    private static (string Remaining, string CSharpCode) ExtractCodeBlock(string source)
    {
        Match match = CodeDirectiveRegex().Match(source);
        if (!match.Success)
        {
            return (source.Trim(), string.Empty);
        }

        int startIndex = match.Index;
        int braceStart = source.IndexOf('{', startIndex + match.Length - 1);
        if (braceStart < 0)
        {
            return (source.Trim(), string.Empty);
        }

        int depth = 0;
        int endIndex = -1;
        bool inString = false;
        bool inVerbatimString = false;
        bool inRawString = false;
        int rawQuoteCount = 0;
        bool inChar = false;
        bool inLineComment = false;
        bool inBlockComment = false;

        for (int i = braceStart; i < source.Length; i++)
        {
            char ch = source[i];
            char next = i + 1 < source.Length ? source[i + 1] : '\0';

            if (inLineComment)
            {
                if (ch == '\n')
                {
                    inLineComment = false;
                }

                continue;
            }

            if (inBlockComment)
            {
                if (ch == '*' && next == '/')
                {
                    inBlockComment = false;
                    i++;
                }

                continue;
            }

            if (inRawString)
            {
                if (ch == '"')
                {
                    int quoteRun = CountConsecutiveQuotes(source, i);
                    if (quoteRun >= rawQuoteCount)
                    {
                        inRawString = false;
                    }

                    i += quoteRun - 1;
                }

                continue;
            }

            if (!inString && !inChar)
            {
                if (ch == '/' && next == '/')
                {
                    inLineComment = true;
                    i++;
                    continue;
                }

                if (ch == '/' && next == '*')
                {
                    inBlockComment = true;
                    i++;
                    continue;
                }
            }

            if (ch == '"' && !inChar)
            {
                if (!inString)
                {
                    bool isVerbatimPrefix = (i > 0 && source[i - 1] == '@')
                        || (i > 1 && source[i - 1] == '$' && source[i - 2] == '@');

                    if (!isVerbatimPrefix)
                    {
                        int quoteRun = CountConsecutiveQuotes(source, i);
                        if (quoteRun >= 3)
                        {
                            inRawString = true;
                            rawQuoteCount = quoteRun;
                            i += quoteRun - 1;
                            continue;
                        }
                    }

                    inString = true;
                    inVerbatimString = isVerbatimPrefix;
                }
                else if (inVerbatimString)
                {
                    if (next == '"')
                    {
                        i++;
                    }
                    else
                    {
                        inString = false;
                        inVerbatimString = false;
                    }
                }
                else if (!IsEscapedByBackslashes(source, i))
                {
                    inString = false;
                }

                continue;
            }

            if (ch == '\'' && !inString)
            {
                if (!inChar)
                {
                    inChar = true;
                }
                else if (!IsEscapedByBackslashes(source, i))
                {
                    inChar = false;
                }

                continue;
            }

            if (inString || inChar)
            {
                continue;
            }

            if (ch == '{')
            {
                depth++;
            }
            else if (ch == '}')
            {
                depth--;
                if (depth == 0)
                {
                    endIndex = i;
                    break;
                }
            }
        }

        if (endIndex < 0)
        {
            string fallbackCode = source.Substring(startIndex).Trim();
            string fallbackBefore = source.Substring(0, startIndex).Trim();
            return (fallbackBefore, fallbackCode);
        }

        string codeBlock = source.Substring(startIndex, endIndex - startIndex + 1).Trim();
        string remaining = (source.Substring(0, startIndex) + source.Substring(endIndex + 1)).Trim();
        return (remaining, codeBlock);
    }

    private static bool IsEscapedByBackslashes(string source, int index)
    {
        int backslashCount = 0;
        for (int j = index - 1; j >= 0 && source[j] == '\\'; j--)
        {
            backslashCount++;
        }

        return (backslashCount & 1) == 1;
    }

    private static (string RazorMarkup, string CssStyles) ExtractStyleBlocks(string source)
    {
        List<string> cssChunks = [];

        string withoutStyles = StyleBlockRegex().Replace(source, match =>
        {
            string innerCss = UnindentCss(match.Groups["css"].Value);
            if (!string.IsNullOrWhiteSpace(innerCss))
            {
                cssChunks.Add(innerCss.Replace("@@", "@"));
            }

            return string.Empty;
        });

        withoutStyles = TrailingStyleCommentRegex().Replace(withoutStyles, string.Empty).Trim();

        string combinedCss = cssChunks.Count == 0
            ? string.Empty
            : string.Join("\n\n", cssChunks).Trim();

        return (withoutStyles, combinedCss);
    }

    private static string UnindentCss(string rawCss)
    {
        string normalized = rawCss.Replace("\r\n", "\n").Trim('\n', '\r');
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return string.Empty;
        }

        string[] lines = normalized.Split('\n');
        int minIndent = int.MaxValue;

        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            int indent = 0;
            while (indent < line.Length && line[indent] == ' ')
            {
                indent++;
            }

            if (indent < minIndent)
            {
                minIndent = indent;
            }
        }

        if (minIndent is 0 or int.MaxValue)
        {
            return normalized.Trim();
        }

        StringBuilder sb = new();
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (i > 0)
            {
                sb.Append('\n');
            }

            sb.Append(line.Length >= minIndent ? line.Substring(minIndent) : line.TrimStart());
        }

        return sb.ToString().Trim();
    }

    private static string BuildScopedCss(string cssStyles)
    {
        if (string.IsNullOrWhiteSpace(cssStyles))
        {
            return string.Empty;
        }

        string scoped = CropperCustomElementSelectorRegex().Replace(
            cssStyles,
            match => $"{match.Groups["prefix"].Value}::deep {match.Groups["tag"].Value}");

        StringBuilder sb = new();
        sb.AppendLine("/* Blazor CSS Isolation (MyComponent.razor.css)");
        sb.AppendLine(" * Keep a root wrapper <div> in MyComponent.razor so ::deep reaches child Cropper.js Web Components. */");
        sb.Append(scoped);

        return sb.ToString().Trim();
    }

    private static string BuildThemeVariablesCss(string cssStyles, string razorMarkup)
    {
        string combined = string.Concat(cssStyles, "\n", razorMarkup);
        SortedSet<string> usedVariables = new(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in MudPaletteVariableRegex().Matches(combined))
        {
            usedVariables.Add(match.Groups["name"].Value.ToLowerInvariant());
        }

        if (usedVariables.Count == 0)
        {
            return string.Empty;
        }

        StringBuilder sb = new();
        sb.AppendLine("/* Standalone CSS Custom Properties (only needed if your app does not use MudBlazor) */");
        sb.AppendLine(":root {");
        foreach (string token in usedVariables)
        {
            (string light, _) = ResolveTokenFallback(token);
            sb.Append("    ").Append(token).Append(": ").Append(light).AppendLine(";");
        }

        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("[data-theme=\"dark\"], .dark-theme {");
        foreach (string token in usedVariables)
        {
            (_, string dark) = ResolveTokenFallback(token);
            sb.Append("    ").Append(token).Append(": ").Append(dark).AppendLine(";");
        }

        sb.Append('}');
        return sb.ToString();
    }

    private static (string Light, string Dark) ResolveTokenFallback(string token)
    {
        if (MudPaletteTokenFallbacks.TryGetValue(token, out (string Light, string Dark) pair))
        {
            return pair;
        }

        return ("#594ae2", "#776be7");
    }

    private static int CountConsecutiveQuotes(string source, int startIndex)
    {
        int count = 0;
        while (startIndex + count < source.Length && source[startIndex + count] == '"')
        {
            count++;
        }

        return count;
    }

    private static string CollapseBlankLines(string text) =>
        ExcessBlankLinesRegex().Replace(text.Replace("\r\n", "\n"), "\n\n").Trim();

    [GeneratedRegex(@"@(namespace|layout|page) .+?\r?\n")]
    private static partial Regex StripDirectiveLinesRegex();

    [GeneratedRegex(@"</?DocsFrame>")]
    private static partial Regex DocsFrameTagRegex();

    [GeneratedRegex(@"(?m)^\s*@code\b\s*\{?")]
    private static partial Regex CodeDirectiveRegex();

    [GeneratedRegex(@"(?s)<style\b[^>]*>(?<css>.*?)</style>")]
    private static partial Regex StyleBlockRegex();

    [GeneratedRegex(@"(?m)^\s*@\*\s*Make sure the size of the image fits perfectly into the container\s*\*@\s*$")]
    private static partial Regex TrailingStyleCommentRegex();

    [GeneratedRegex(@"(?m)(?<prefix>(?:^|[,}\n])\s*(?:[^{},\n]+?\s+)?)(?<!::deep\s)(?<tag>cropper-(?:canvas|image|selection|shade|handle|grid|crosshair|viewer))\b")]
    private static partial Regex CropperCustomElementSelectorRegex();

    [GeneratedRegex(@"var\(\s*(?<name>--mud-palette-[a-zA-Z0-9-]+)")]
    private static partial Regex MudPaletteVariableRegex();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex ExcessBlankLinesRegex();
}

