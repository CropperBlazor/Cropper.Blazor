using System.Globalization;
using System.Reflection;
using System.Text;
using MudBlazor;

namespace Cropper.Blazor.Shared.Extensions
{
    // Adaptation from : https://stackoverflow.com/questions/1312166/print-full-signature-of-a-method-from-a-methodinfo/1312321
    public static partial class MethodInfoExtensions
    {
        /// <summary>
        /// Return the method signature as a string.
        /// </summary>
        /// <param name="method">The Method</param>
        /// <param name="callable">Return as an callable string(public void a(string b) would return a(b))</param>
        /// <returns>Method signature</returns>
        public static string GetSignature(this MethodInfo method, bool callable = false)
        {
            // Define local variables
            var firstParameter = true;
            var secondParameter = false;
            var stringBuilder = new StringBuilder();

            // Define the method access
            if (callable == false)
            {
                // Append return type
                stringBuilder.Append(method.ReturnType.TypeName().RemoveNamespace());
                stringBuilder.Append(' ');
            }

            // Add the name of the method
            stringBuilder.Append(method.Name);

            // Add generics method
            if (method.IsGenericMethod)
            {
                stringBuilder.Append('<');

                foreach (var genericArgument in method.GetGenericArguments())
                {
                    if (firstParameter)
                    {
                        firstParameter = false;
                    }
                    else
                    {
                        stringBuilder.Append(", ");
                    }

                    stringBuilder.Append(genericArgument.TypeName());
                }

                stringBuilder.Append('>');
            }

            stringBuilder.Append('(');
            firstParameter = true;

            foreach (var parameter in method.GetParameters())
            {
                if (firstParameter)
                {
                    firstParameter = false;

                    if (method.IsDefined(typeof(System.Runtime.CompilerServices.ExtensionAttribute), false))
                    {
                        if (callable)
                        {
                            secondParameter = true;
                            continue;
                        }
                        stringBuilder.Append("this ");
                    }
                }
                else if (secondParameter == true)
                {
                    secondParameter = false;
                }
                else
                {
                    stringBuilder.Append(", ");
                }

                if (parameter.ParameterType.IsByRef)
                {
                    stringBuilder.Append("ref ");
                }
                else if (parameter.IsOut)
                {
                    stringBuilder.Append("out ");
                }

                if (!callable)
                {
                    stringBuilder.Append(parameter.ParameterType.TypeName());
                    stringBuilder.Append(' ');
                }

                stringBuilder.Append(parameter.Name);

                if (parameter.DefaultValue is not DBNull)
                {
                    bool isStruct = parameter.ParameterType.IsValueType && !parameter.ParameterType.IsPrimitive;

                    if (isStruct)
                    {
                        stringBuilder.Append($" = default");
                    }
                    else
                    {
                        stringBuilder.Append($" = {PresentDefaultValue(parameter.DefaultValue)}");
                    }
                }
            }

            stringBuilder.Append(')');

            // Return final result
            return stringBuilder.ToString();
        }

        private static string FormatInvariant(object value)
        {
            return value switch
            {
                bool boolValue => boolValue ? "true" : "false",
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
            };
        }

        public static string PresentDefaultValue(this object? value, PropertyInfo? propertyInfo = null)
        {
            if (value is null)
            {
                return "null";
            }

            Type type = value.GetType();

            if (type == typeof(string))
            {
                if (value.ToString() == string.Empty)
                {
                    return "";
                }
                else
                {
                    return $"\"{value}\"";
                }
            }

            if (type.IsEnum)
            {
                return $"{type.Name}.{value}";
            }

            if (Nullable.GetUnderlyingType(type) != null)
            {
                return FormatInvariant(value);
            }

            if (type.IsGenericType) // for instance event callbacks
            {
                if (propertyInfo == null)
                {
                    return "";
                }
                else
                {
                    var propertyType = propertyInfo.PropertyType;

                    // Default value for the property type
                    object? defaultValue = propertyType.IsValueType
                        ? Activator.CreateInstance(propertyType)
                        : null;

                    return PresentDefaultValue(defaultValue);
                }
            }

            if (type.IsValueType)
            {
                return FormatInvariant(value);
            }

            if (type.IsClass)
            {
                return type.Name;
            }

            return "";
        }

        public static string GetAliases(string value, Type? type = null)
        {
            switch (value.ToUpperInvariant())
            {
                case "STRING": return "string";
                case "INT16": return "short";
                case "INT32": return "int";
                case "INT64": return "long";
                case "INTPTR": return "nint";
                case "UINT16": return "ushort";
                case "UINT32": return "uint";
                case "UINT64": return "ulong";
                case "UINTPTR": return "nuint";
                case "DOUBLE": return "double";
                case "DECIMAL": return "decimal";
                case "OBJECT": return "object";
                case "VOID": return "void";
                case "BOOLEAN": return "bool";
                case "SBYTE": return "sbyte";
                case "CHAR": return "char";
                case "FLOAT": return "float";
                default:
                    {
                        if (type != null)
                        {
                            return string.IsNullOrWhiteSpace(type.FullName) ? type.Name.RemoveNamespace() : type.FullName.RemoveNamespace();
                        }
                        else
                        {
                            return value.RemoveNamespace();
                        }
                    }
            }
        }

        /// <summary>
        /// Get full type name with full namespace names
        /// </summary>
        /// <param name="type">Type. May be generic or nullable</param>
        /// <returns>Full type name, fully qualified namespaces</returns>
        public static string TypeName(this Type type, bool isShowGenericPart = true, Func<string, string>? GenericArgumentFormatter = null)
        {
            var first = true;
            var nullableType = Nullable.GetUnderlyingType(type);

            if (nullableType != null)
            {
                return (nullableType.Name + "?").RemoveNamespace();
            }

            if (!(type.IsGenericType && type.Name.Contains('`')))
            {
                return GetAliases(type.Name.ToUpperInvariant(), type);
            }

            StringBuilder stringBuilder = new(type.Name.Substring(0, type.Name.IndexOf('`')));

            if (isShowGenericPart)
            {
                stringBuilder.Append(GenericArgumentFormatter is not null ? "&lt;" : "<");

                foreach (var t in type.GetGenericArguments())
                {
                    if (!first)
                    {
                        stringBuilder.Append(", ");
                    }

                    string typeName = t.TypeName();

                    if (GenericArgumentFormatter is not null)
                    {
                        typeName = GenericArgumentFormatter(typeName);
                    }

                    stringBuilder.Append(typeName);

                    first = false;
                }

                stringBuilder.Append(GenericArgumentFormatter is not null ? "&gt;" : ">");
            }

            // Return result
            return stringBuilder.ToString();
        }

        public static string RemoveNamespace(this string value)
        {
            var splittedValue = value.Split('.');
            return splittedValue[splittedValue.Length - 1];
        }

        public static (string enumName, string enumItemName) RemoveNamespaceFromEnumValue(this string value)
        {
            var splittedValue = value.Split('.');
            var lengthValue = splittedValue.Length;

            return (splittedValue[lengthValue - 2], splittedValue[lengthValue - 1]);
        }

        public static string GetFormattedReturnSignature(this MethodInfo method, bool callable = false)
        {
            // Return final result
            return method.ReturnType.GetFormattedReturnSignature(callable);
        }

        public static string GetFormattedReturnSignature(this Type type, bool callable = false)
        {
            // Define local variables
            var stringBuilder = new StringBuilder();

            // Define the method access
            if (callable == false)
            {
                // Append return type
                stringBuilder.Append(type.TypeName(GenericArgumentFormatter: CreateLink));
                stringBuilder.Append(' ');
            }

            // Return final result
            return stringBuilder.ToString();
        }

        public static string CreateLink(this string name)
        {
            if (name is "string" or "bool" or "int" or "long" or "float" or "double" or "decimal" or "void" or "object" or "byte[]")
            {
                return $"<code>{name}</code>";
            }
            else if (name == "CancellationToken")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.threading.cancellationtoken\">{name}</a>";
            }
            else if (name == "Stream")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.io.stream\">{name}</a>";
            }
            else if (name == "Task")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task\">{name}</a>";
            }
            else if (name == "ValueTask")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.valuetask\">{name}</a>";
            }
            else if (name == "Func")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.func-2\">{name}</a>";
            }
            else if (name == "IAsyncEnumerable")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.iasyncenumerable-1\">{name}</a>";
            }
            else if (name == "Action")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.action-1\">{name}</a>";
            }
            else if (name == "IBrowserFile")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.forms.ibrowserfile\">{name}</a>";
            }
            else if (name == "ElementReference")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.elementreference\">{name}</a>";
            }
            else if (name == "DotNetStreamReference")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.dotnetstreamreference\">{name}</a>";
            }
            else if (name == "DotNetObjectReference")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.dotnetobjectreference\">{name}</a>";
            }
            else if (name == "ErrorEventArgs")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.web\">{name}</a>";
            }
            else if (name == "RenderFragment")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.renderfragment\">{name}</a>";
            }
            else if (name == "MemoryStream")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/system.io.memorystream\">{name}</a>";
            }
            else if (name == "IJSObjectReference")
            {
                return $"<a target=\"_blank\" rel=\"noopener\" style=\"color: var(--mud-palette-primary); \" href=\"https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.ijsobjectreference\">{name}</a>";
            }
            else
            {
                // Split the input string by angle brackets '<' and '>'
                string[] parts = name.Split('<', '>');

                // Get the first word inside the angle brackets
                if (parts.Length > 1)
                {
                    string? firstWord = parts[1].Trim();

                    StringBuilder stringBuilder = new StringBuilder();
                    stringBuilder.Append(CreateLink(parts.First()));
                    stringBuilder.Append("<");
                    stringBuilder.Append(CreateLink(firstWord));
                    stringBuilder.Append(">");

                    return stringBuilder.ToString();
                }
            }

            return $"<a target=\"_blank\" style=\"color: var(--mud-palette-primary); \" href=\"api/{name}\">{name}</a>";
        }
    }
}
