using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using ColorCode;

namespace Cropper.Blazor.Client.Compiler
{
    public partial class ExamplesMarkup
    {
        public bool Execute()
        {
            var newFiles = new StringBuilder();
            var success = true;
            var noOfFilesUpdated = 0;
            var noOfFilesCreated = 0;

            try
            {
                var formatter = new HtmlClassFormatter(StyleDictionaryKebabCase.KebabCase);
                var lastCheckedTime = new DateTime();
                if (File.Exists(Paths.NewFilesToBuildPath))
                {
                    var lastNewFilesToBuild = new FileInfo(Paths.NewFilesToBuildPath);
                    lastCheckedTime = lastNewFilesToBuild.LastWriteTime;
                }

                var directoryInfo = new DirectoryInfo(Paths.DocsDirPath);

                foreach (var entry in directoryInfo.GetFiles("*.razor", SearchOption.AllDirectories))
                {
                    if (entry.Name.EndsWith("Code.razor", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!entry.Name.Contains(Paths.ExampleDiscriminator, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var markupPath = entry.FullName.Replace("Examples", "Code").Replace(".razor", "Code.html");
                    var currentCode = File.Exists(markupPath) ? File.ReadAllText(markupPath) : string.Empty;

                    if (entry.LastWriteTime < lastCheckedTime
                        && currentCode.Length > 0
                        && currentCode.Contains("data-code-tab=", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var markupDir = Path.GetDirectoryName(markupPath);
                    if (!string.IsNullOrEmpty(markupDir) && !Directory.Exists(markupDir))
                    {
                        Directory.CreateDirectory(markupDir);
                    }

                    ExampleSourceSections sections = ExampleSourceParts.ParseFile(entry.FullName);

                    var cb = new CodeBuilder();
                    cb.AddLine("<div class=\"mud-codeblock\">");

                    if (!string.IsNullOrWhiteSpace(sections.RazorMarkup))
                    {
                        AppendPane(cb, "razor", FormatRazorHtml(formatter, sections.RazorMarkup));
                    }

                    if (!string.IsNullOrWhiteSpace(sections.CSharpCode))
                    {
                        AppendPane(cb, "csharp", FormatCSharpHtml(formatter, sections.CSharpCode));
                    }

                    if (!string.IsNullOrWhiteSpace(sections.CssStyles))
                    {
                        AppendPane(cb, "css", FormatCssHtml(formatter, sections.CssStyles));
                    }

                    if (!string.IsNullOrWhiteSpace(sections.ScopedCssStyles))
                    {
                        AppendPane(cb, "scoped-css", FormatCssHtml(formatter, sections.ScopedCssStyles));
                    }

                    if (!string.IsNullOrWhiteSpace(sections.ThemeVariablesCss))
                    {
                        AppendPane(cb, "theme-vars", FormatCssHtml(formatter, sections.ThemeVariablesCss));
                    }

                    AppendPane(cb, "full", BuildFullSourceHtml(formatter, sections.FullSource));

                    cb.AddLine("</div>");

                    string built = cb.ToString();
                    if (currentCode != built)
                    {
                        File.WriteAllText(markupPath, built);
                        if (currentCode.Length == 0)
                        {
                            newFiles.AppendLine(markupPath);
                            noOfFilesCreated++;
                        }
                        else
                        {
                            noOfFilesUpdated++;
                        }
                    }
                }

                File.WriteAllText(Paths.NewFilesToBuildPath, newFiles.ToString());
            }
            catch (Exception e)
            {
                Console.WriteLine($"Error generating examples markup : {e.Message}");
                success = false;
            }

            Console.WriteLine($"Docs.Compiler updated {noOfFilesUpdated} generated files");
            Console.WriteLine($"Docs.Compiler generated {noOfFilesCreated} new files");
            return success;
        }

        private static void AppendPane(CodeBuilder cb, string tabKey, string formattedHtml)
        {
            cb.AddLine($"<div class=\"docs-code-pane\" data-code-tab=\"{tabKey}\">");
            cb.AddLine(formattedHtml.ToLfLineEndings());
            cb.AddLine("</div>");
        }

        private static string FormatRazorHtml(HtmlClassFormatter formatter, string razorMarkup)
        {
            string placeholderSafe = razorMarkup.Replace("@", "PlaceholdeR").Trim();
            string html = formatter.GetHtmlString(placeholderSafe, Languages.Html).Replace("PlaceholdeR", "@");
            return AttributePostprocessing(html).Replace("@", "<span class=\"at-sign\">&#64;</span>");
        }

        private static string FormatCSharpHtml(HtmlClassFormatter formatter, string csharpCode) =>
            formatter.GetHtmlString(csharpCode, Languages.CSharp)
                .Replace("@", "<span class=\"at-sign\">&#64;</span>");

        private static string FormatCssHtml(HtmlClassFormatter formatter, string cssCode) =>
            formatter.GetHtmlString(cssCode, Languages.Css);

        private static string BuildFullSourceHtml(HtmlClassFormatter formatter, string fullSource)
        {
            string[] blocks = fullSource.Split("@code", 2, StringSplitOptions.None);
            StringBuilder sb = new();
            string head = blocks[0].Trim();
            if (!string.IsNullOrWhiteSpace(head))
            {
                sb.AppendLine(FormatRazorHtml(formatter, head));
            }

            if (blocks.Length == 2)
            {
                sb.Append(FormatCSharpHtml(formatter, "@code" + blocks[1]));
            }

            return sb.ToString();
        }

        public static string AttributePostprocessing(string html)
        {
            return HtmlAttributeValueSpanRegularExpression().Replace(html, new MatchEvaluator(m =>
            {
                var value = m.Groups["value"].Value;
                return
                    $@"<span class=""quot"">&quot;</span>{AttributeValuePostprocessing(value)}<span class=""quot"">&quot;</span>";
            }));
        }

        private static string AttributeValuePostprocessing(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;
            if (value is "true" or "false")
                return $"<span class=\"keyword\">{value}</span>";
            if (AlphanumericDotAlphanumericRegularExpression().IsMatch(value))
            {
                var tokens = value.Split('.');
                return $"<span class=\"enum\">{tokens[0]}</span><span class=\"enum-value\">.{tokens[1]}</span>";
            }

            if (AlphanumericRegularExpression().IsMatch(value))
            {
                return $"<span class=\"sharp-variable\">{value}</span>";
            }

            return $"<span class=\"html-attribute-value\">{value}</span>";
        }

        [GeneratedRegex(@"<span class=""html-attribute-value"">&quot;(?'value'.*?)&quot;</span>")]
        private static partial Regex HtmlAttributeValueSpanRegularExpression();

        [GeneratedRegex("^[A-Z][A-Za-z0-9]+[.][A-Za-z][A-Za-z0-9]+$")]
        private static partial Regex AlphanumericDotAlphanumericRegularExpression();

        [GeneratedRegex("^@[A-Za-z0-9]+$")]
        private static partial Regex AlphanumericRegularExpression();
    }
}
