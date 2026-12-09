using System.Reflection;
using System.Text.RegularExpressions;
using Cropper.Blazor.Shared.Extensions;

namespace Cropper.Blazor.Client.Models
{
    // this is needed for the api docs 
    public static partial class DocStrings
    {
        /* To speed up the method, run it in this way:
         *   string saveTypename = DocStrings.GetSaveTypename(type);  // calculate it only once
         *   DocStrings.GetMemberDescription(saveTypename, member);
         */
        public static string? GetMemberDescription(string saveTypename, MemberInfo member, bool isContract, bool? isComponentContract)
        {
            string name;

            if (member is PropertyInfo property)
            {
                if (isContract || isComponentContract == true)
                {
                    name = saveTypename.Replace("<>", string.Empty) + "_property_" + property.Name;
                }
                else
                {
                    name = saveTypename + "_" + property.Name;
                }
            }
            else if (member is MethodInfo method)
            {
                name = saveTypename + "_method_" + GetSaveMethodIdentifier(method);
            }
            else
            {
                throw new Exception("Implemented only for properties and methods.");
            }

            return GetDocStrings(name);
        }

        public static string? GetEnumValueDescription(string enumName, string? enumValue)
        {
            string name = $"{enumName}_enum_{enumValue}";

            return GetDocStrings(name);
        }

        public static string? GetEnumDescription(string enumName)
        {
            string name = $"{enumName}_enum";

            return GetDocStrings(name);
        }

        public static string? GetClassDescription(string className)
        {
            string name = $"{className}_class";

            return GetDocStrings(name);
        }

        public static string? GetInterfaceDescription(string interfaceName)
        {
            string name = $"{interfaceName}_interface";

            return GetDocStrings(name);
        }

        private static string? GetDocStrings(string name)
        {
            var field = typeof(DocStrings).GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.GetField);

            if (field == null)
            {
                return null;
            }

            return field.GetValue(null) as string;
        }

        public static string GetSaveTypename(Type t) => DotRegex().Replace(t.ConvertToCSharpSource(), "_").Replace("<T>", "").TrimEnd('_');

        private static string GetSaveMethodIdentifier(MethodInfo method) => NonIdentifierCharRegex().Replace((method.ToString() ?? string.Empty)
            .Replace("Cropper.Blazor.Docs.Models.T", "T"), "_");  // method signature

        [GeneratedRegex(@"[\.]")]
        private static partial Regex DotRegex();

        [GeneratedRegex("[^A-Za-z0-9_]")]
        private static partial Regex NonIdentifierCharRegex();
    }
}
