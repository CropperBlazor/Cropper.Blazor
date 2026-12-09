using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Cropper.Blazor.Components;
using Cropper.Blazor.Shared.Extensions;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Compiler
{
    public partial class DocStrings
    {
        private static string[] hiddenMethods = { "ToString", "GetType", "GetHashCode", "Equals", "SetParametersAsync", "ReferenceEquals" };

        public bool Execute()
        {
            var success = true;
            try
            {
                var currentCode = string.Empty;
                if (File.Exists(Paths.DocStringsFilePath))
                {
                    currentCode = File.ReadAllText(Paths.DocStringsFilePath);
                }

                var cb = new CodeBuilder();
                cb.AddHeader();
                cb.AddLine("namespace Cropper.Blazor.Client.Models");
                cb.AddLine("{");
                cb.IndentLevel++;
                cb.AddLine("public static partial class DocStrings");
                cb.AddLine("{");
                cb.IndentLevel++;

                Assembly assembly = typeof(CropperComponent).Assembly;
                IOrderedEnumerable<Type> types = assembly
                    .GetExportedTypes()
                    .Where(x => x.FullName != null && x.FullName.StartsWith("Cropper.Blazor."))
                    .OrderBy(t => GetSaveTypename(t));

                foreach (var type in types)
                {
                    foreach (var property in type.GetPropertyInfosWithAttribute<ParameterAttribute>())
                    {
                        string doc = property.GetDocumentation() ?? "";
                        doc = NormalizeWord(doc);
                        doc = ConvertCrefToHTML(doc);
                        doc = ConvertMarkdownToHTML(doc);

                        //doc = Regex.Replace(doc, @"</?.+?>", "");  // remove all other XML tags
                        cb.AddLine($"public const string {GetSaveTypename(type)}_{property.Name} = @\"{EscapeDescription(doc).Trim()}\";\n");
                    }

                    // TableContext was causing conflicts due to the imperfect mapping from the name of class to the name of field in DocStrings
                    if (type.IsSubclassOf(typeof(Attribute)) || GetSaveTypename(type) == "TypeInference"
                            || GetSaveTypename(type).StartsWith("EventUtil_"))
                        continue;

                    foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy))
                    {
                        if (!hiddenMethods.Contains(method.Name) && !method.Name.StartsWith("set_"))
                        {
                            // omit methods defined in System.Enum
                            if (GetBaseDefinitionClass(method) == typeof(Enum))
                                continue;

                            bool isProperty = method.Name.StartsWith("get_");

                            string doc = method.GetDocumentation(isProperty) ?? "";
                            string formattedReturnSignature = method.GetFormattedReturnSignature();

                            doc = ConvertSeeTagsForMethod(doc, formattedReturnSignature);
                            doc = NormalizeWord(doc);
                            doc = ConvertCrefToHTML(doc);
                            doc = ConvertMarkdownToHTML(doc);

                            if (isProperty)
                            {
                                cb.AddLine($"public const string {GetSaveTypename(type)}_property_{method.Name.Replace("get_", string.Empty)} = @\"{EscapeDescription(doc).Trim()}\";\n");
                            }
                            else
                            {
                                cb.AddLine($"public const string {GetSaveTypename(type)}_method_{GetSaveMethodIdentifier(method)} = @\"{EscapeDescription(doc)}\";\n");
                            }
                        }
                    }

                    if (type.IsEnum)
                    {
                        string[] enumNames = type.GetEnumNames();
                        string docEnum = type.GetDocumentation() ?? "";
                        docEnum = NormalizeWord(docEnum);
                        docEnum = ConvertCrefToHTML(docEnum);
                        docEnum = ConvertMarkdownToHTML(docEnum);
                        string description = EscapeDescription(docEnum).Trim();

                        cb.AddLine($"public const string {GetSaveTypename(type)}_enum = @\"{description}\";\n");

                        foreach (string enumItemName in enumNames)
                        {
                            Enum enumValue = (Enum)Enum.Parse(type, enumItemName);
                            string doc = enumValue.GetDocumentation() ?? "";
                            doc = NormalizeWord(doc);
                            doc = ConvertCrefToHTML(doc);
                            doc = ConvertMarkdownToHTML(doc);

                            string descriptionItemValue = EscapeDescription(doc).Trim();

                            cb.AddLine($"public const string {GetSaveTypename(type)}_enum_{enumItemName} = @\"{descriptionItemValue}\";\n");
                        }
                    }
                    else if (type.IsClass)
                    {
                        string doc = type.GetDocumentation();

                        if (doc is not null)
                        {
                            doc = NormalizeWord(doc);
                            doc = ConvertCrefToHTML(doc);
                            doc = ConvertMarkdownToHTML(doc);
                            string description = EscapeDescription(doc).Trim();

                            cb.AddLine($"public const string {GetSaveTypename(type)}_class = @\"{description}\";\n");
                        }
                    }
                    else if (type.IsInterface)
                    {
                        string doc = type.GetDocumentation();

                        if (doc is not null)
                        {
                            doc = NormalizeWord(doc);
                            doc = ConvertCrefToHTML(doc);
                            doc = ConvertMarkdownToHTML(doc);
                            string description = EscapeDescription(doc).Trim();

                            cb.AddLine($"public const string {GetSaveTypename(type)}_interface = @\"{description}\";\n");
                        }
                    }
                }

                cb.IndentLevel--;
                cb.AddLine("}");
                cb.IndentLevel--;
                cb.AddLine("}");

                if (currentCode != cb.ToString())
                {
                    File.WriteAllText(Paths.DocStringsFilePath, cb.ToString());
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Error generating {Paths.DocStringsFilePath} : {e.Message}");
                success = false;
            }

            return success;
        }

        private static string GetSaveTypename(Type t) => SaveTypenameRegex().Replace(t.ConvertToCSharpSource(), "_").TrimEnd('_');

        /* Methods can be overloaded so the method name doesn't identify it uniquely. Instead of method name we need the method signature.
         * Currently the return type of a method is also used, but probably it can be removed.
         *
         * Alternatively we could use the format similar to this used in XML documentation - it will be even better because I think it is
         * less likely to be changed in the future. See XmlDocumentation.cs for a method computing identifiers.
         */
        private static string GetSaveMethodIdentifier(MethodInfo method) => SaveMethodIdentifierRegex().Replace(method.ToString(), "_");

        private static Type GetBaseDefinitionClass(MethodInfo m) => m.GetBaseDefinition().DeclaringType;

        private static string ConvertMarkdownToHTML(string markdownText)
        {
            // Define a regular expression pattern to match Markdown elements with URLs and text
            string pattern = "<(\\w+) href=\"(.*?)\">(.*?)</\\1>";

            // Replace Markdown elements with HTML links
            string htmlText = Regex.Replace(markdownText, pattern, "<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"$2\">$3</a>");

            return htmlText;
        }

        private static string ConvertCrefToHTML(string markdownText)
        {
            // Replace <see langword="..." /> and <paramref name="..." /> tags with clean inline code
            string processed = ParamRefRegex().Replace(markdownText, "<code>$1</code>");
            processed = LangwordSeeRegex().Replace(processed, "<code>$1</code>");

            // Define a regular expression pattern to match XML cref tags
            string pattern = $"<(\\w+) cref=\"([^\"]+)\" />";

            // Replace cref elements with HTML links or inline code
            string htmlText = Regex.Replace(processed, pattern, match =>
            {
                string result = match.Groups[2].Value;
                string value = result.RemoveNamespace();

                if (result.StartsWith("M:") || result.StartsWith("P:") || result.StartsWith("F:"))
                {
                    string member = result.Substring(2);
                    int parenIndex = member.IndexOf('(');
                    if (parenIndex >= 0)
                    {
                        member = member.Substring(0, parenIndex);
                    }

                    return $"<code>{member.RemoveNamespace()}</code>";
                }

                if (result.EndsWith("Microsoft.AspNetCore.Components.Web.ErrorEventArgs"))
                {
                    return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.web.erroreventargs\">{value}</a>";
                }
                else if (result.Contains("Cropper.Blazor.Models.CropperComponentType"))
                {
                    (string enumName, string enumItemName) = result.RemoveNamespaceFromEnumValue();

                    return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"api/{enumName}\">{enumName}.{enumItemName}</a>";
                }
                else if (result.EndsWith("Cropper.Blazor.Components.CropperComponent.IsErrorLoadImage"))
                {
                    return value;
                }
                else if (result.EndsWith("System.Threading.Tasks.Task"))
                {
                    return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task\">{value}</a>";
                }
                else if (result.EndsWith("System.IO.Stream"))
                {
                    return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.io.stream\">{value}</a>";
                }
                else if (result.EndsWith("System.IO.MemoryStream"))
                {
                    return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.io.memorystream\">{value}</a>";
                }
                else if (result.EndsWith("System.IDisposable"))
                {
                    return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.idisposable\">{value}</a>";
                }
                else if (result.EndsWith("Microsoft.JSInterop.JSDisconnectedException"))
                {
                    return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.jsdisconnectedexception\">{value}</a>";
                }
                else if (result.EndsWith("Microsoft.AspNetCore.Components.Web.EventHandlers"))
                {
                    return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.web.eventhandlers\">{value}</a>";
                }
                else if (result.EndsWith("Microsoft.AspNetCore.Components.EventHandlerAttribute"))
                {
                    return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.eventhandlerattribute\">{value}</a>";
                }
                else if (result.StartsWith("T:System.") || result.StartsWith("T:Microsoft."))
                {
                    string cleanName = value.Split('`')[0];
                    return $"<code>{cleanName}</code>";
                }

                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"api/{value}\">{value}</a>";
            });

            return htmlText;
        }

        private static string ConvertSeeTagsForMethod(string doc, string formattedReturnSignature)
        {
            string result = doc
                .Replace("<br />", "")
                .Replace("<see cref=\"T:Microsoft.JSInterop.IJSObjectReference\" />", "<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.ijsobjectreference\">IJSObjectReference</a>")
                .Replace("<see cref=\"T:Microsoft.AspNetCore.Components.ElementReference\" />", "<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.elementreference\">ElementReference</a>")
                .Replace("<see cref=\"T:Microsoft.AspNetCore.Components.Forms.IBrowserFile\" />", "<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.forms.ibrowserfile\">IBrowserFile</a>")
                .Replace("<see cref=\"T:Microsoft.JSInterop.DotNetObjectReference\" />", "<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.dotnetobjectreference\">DotNetObjectReference</a>")
                .Replace("<see cref=\"T:Microsoft.JSInterop.DotNetStreamReference\" />", "<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.dotnetstreamreference\">DotNetStreamReference</a>")
                .Replace("<see cref=\"T:System.Threading.Tasks.ValueTask\" />", "<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.valuetask\">ValueTask</a>")
                .Replace("<see cref=\"T:System.Threading.Tasks.ValueTask`1\" />", $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.valuetask\">{formattedReturnSignature}</a>")
                .Replace("<see cref=\"T:System.Threading.Tasks.Task\" />", "<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task\">Task</a>")
                .Replace("<see cref=\"T:System.Threading.Tasks.Task`1\" />", $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task\">{formattedReturnSignature}</a>")
                .Replace("<see cref=\"T:System.Nullable`1\" />", $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.nullable-1\">{formattedReturnSignature}</a>")
                .Replace("<see cref=\"T:Cropper.Blazor.Events.JSEventData`1\" />", "<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"api/JSEventData\">JSEventData</a>")
                .Replace("<see cref=\"T:System.Threading.CancellationToken\" />", "<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.threading.cancellationtoken\">CancellationToken</a>");

            return result;
        }

        private static string NormalizeWord(string doc)
        {
            //string.Join(" ", doc.Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries));
            return WhitespaceRegex().Replace(doc, " ");
        }

        private static string EscapeDescription(string doc)
        {
            return doc.Replace("\"", "\"\"");
        }

        [GeneratedRegex(@"[\.,<>]")]
        private static partial Regex SaveTypenameRegex();

        [GeneratedRegex("[^A-Za-z0-9_]")]
        private static partial Regex SaveMethodIdentifierRegex();

        [GeneratedRegex(@"\s+")]
        private static partial Regex WhitespaceRegex();

        [GeneratedRegex("<paramref name=\"([^\"]+)\"\\s*/>")]
        private static partial Regex ParamRefRegex();

        [GeneratedRegex("<see langword=\"([^\"]+)\"\\s*/>")]
        private static partial Regex LangwordSeeRegex();

        [GeneratedRegex("<see cref=\"[TFPME]:(Cropper\\.)?([^>]+)\" */>")]
        private static partial Regex ConvertSeeTagsRegex();
    }
}
