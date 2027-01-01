#nullable enable

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;

namespace Cropper.Blazor.Client.Compiler.Reflection
{
    // Adaptation from : https://stackoverflow.com/questions/1312166/print-full-signature-of-a-method-from-a-methodinfo/1312321
    public static class MethodInfoExtensions
    {
        private static readonly FrozenDictionary<string, string> ExternalTypeLinks = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Object"] = "https://learn.microsoft.com/en-us/dotnet/api/system.object",
            ["ValueType"] = "https://learn.microsoft.com/en-us/dotnet/api/system.valuetype",
            ["Enum"] = "https://learn.microsoft.com/en-us/dotnet/api/system.enum",
            ["Exception"] = "https://learn.microsoft.com/en-us/dotnet/api/system.exception",
            ["ArgumentException"] = "https://learn.microsoft.com/en-us/dotnet/api/system.argumentexception",
            ["ArgumentNullException"] = "https://learn.microsoft.com/en-us/dotnet/api/system.argumentnullexception",
            ["ArgumentOutOfRangeException"] = "https://learn.microsoft.com/en-us/dotnet/api/system.argumentoutofrangeexception",
            ["InvalidOperationException"] = "https://learn.microsoft.com/en-us/dotnet/api/system.invalidoperationexception",
            ["ObjectDisposedException"] = "https://learn.microsoft.com/en-us/dotnet/api/system.objectdisposedexception",
            ["OperationCanceledException"] = "https://learn.microsoft.com/en-us/dotnet/api/system.operationcanceledexception",
            ["TaskCanceledException"] = "https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.taskcanceledexception",
            ["IDisposable"] = "https://learn.microsoft.com/en-us/dotnet/api/system.idisposable",
            ["IAsyncDisposable"] = "https://learn.microsoft.com/en-us/dotnet/api/system.iasyncdisposable",
            ["ISerializable"] = "https://learn.microsoft.com/en-us/dotnet/api/system.runtime.serialization.iserializable",
            ["Guid"] = "https://learn.microsoft.com/en-us/dotnet/api/system.guid",
            ["Uri"] = "https://learn.microsoft.com/en-us/dotnet/api/system.uri",
            ["TimeSpan"] = "https://learn.microsoft.com/en-us/dotnet/api/system.timespan",
            ["CancellationToken"] = "https://learn.microsoft.com/en-us/dotnet/api/system.threading.cancellationtoken",
            ["Stream"] = "https://learn.microsoft.com/en-us/dotnet/api/system.io.stream",
            ["Task"] = "https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task",
            ["ValueTask"] = "https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.valuetask",
            ["Func"] = "https://learn.microsoft.com/en-us/dotnet/api/system.func-2",
            ["IAsyncEnumerable"] = "https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.iasyncenumerable-1",
            ["IEnumerable"] = "https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.ienumerable-1",
            ["IList"] = "https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.ilist-1",
            ["IReadOnlyList"] = "https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.ireadonlylist-1",
            ["IDictionary"] = "https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.idictionary-2",
            ["IReadOnlyDictionary"] = "https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.ireadonlydictionary-2",
            ["Dictionary"] = "https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.dictionary-2",
            ["Action"] = "https://learn.microsoft.com/en-us/dotnet/api/system.action-1",
            ["ComponentBase"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.componentbase",
            ["IComponent"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.icomponent",
            ["IHandleEvent"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.ihandleevent",
            ["IHandleAfterRender"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.ihandleafterrender",
            ["EventCallback"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.eventcallback",
            ["IBrowserFile"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.forms.ibrowserfile",
            ["ElementReference"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.elementreference",
            ["DotNetStreamReference"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.dotnetstreamreference",
            ["DotNetObjectReference"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.dotnetobjectreference",
            ["ErrorEventArgs"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.web.erroreventargs",
            ["RenderFragment"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.renderfragment",
            ["MemoryStream"] = "https://learn.microsoft.com/en-us/dotnet/api/system.io.memorystream",
            ["IJSRuntime"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.ijsruntime",
            ["IJSObjectReference"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.ijsobjectreference",
            ["JSException"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.jsexception",
            ["JSDisconnectedException"] = "https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.jsdisconnectedexception"
        }.ToFrozenDictionary(StringComparer.Ordinal);

        private static readonly FrozenDictionary<string, string> BuiltInTypeNameAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["String"] = "string",
            ["Int16"] = "short",
            ["Int32"] = "int",
            ["Int64"] = "long",
            ["IntPtr"] = "nint",
            ["UInt16"] = "ushort",
            ["UInt32"] = "uint",
            ["UInt64"] = "ulong",
            ["UIntPtr"] = "nuint",
            ["Double"] = "double",
            ["Decimal"] = "decimal",
            ["Object"] = "object",
            ["Void"] = "void",
            ["Boolean"] = "bool",
            ["SByte"] = "sbyte",
            ["Char"] = "char",
            ["Single"] = "float",
            ["Float"] = "float"
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

        public static bool TryGetExternalTypeLink(string typeName, out string? href) =>
            ExternalTypeLinks.TryGetValue(typeName, out href);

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
                        stringBuilder.Append(" = default");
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

        public static string GetSignature(this ConstructorInfo constructor)
        {
            StringBuilder stringBuilder = new();
            if (!constructor.IsPublic && constructor.IsFamily)
            {
                stringBuilder.Append("protected ");
            }

            Type declaringType = constructor.DeclaringType!;
            int genericTickIndex = declaringType.Name.IndexOf('`');
            string typeName = genericTickIndex >= 0
                ? declaringType.Name[..genericTickIndex]
                : declaringType.Name;
            stringBuilder.Append(typeName);
            stringBuilder.Append('(');

            bool firstParameter = true;
            foreach (ParameterInfo parameter in constructor.GetParameters())
            {
                if (firstParameter)
                {
                    firstParameter = false;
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

                stringBuilder.Append(parameter.ParameterType.TypeName());
                stringBuilder.Append(' ');
                stringBuilder.Append(parameter.Name);

                if (parameter.DefaultValue is not DBNull)
                {
                    bool isStruct = parameter.ParameterType.IsValueType && !parameter.ParameterType.IsPrimitive;
                    if (isStruct)
                    {
                        stringBuilder.Append(" = default");
                    }
                    else
                    {
                        stringBuilder.Append($" = {PresentDefaultValue(parameter.DefaultValue)}");
                    }
                }
            }

            stringBuilder.Append(')');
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

            if (value is IEnumerable<decimal> decimalSequence)
            {
                return $"[{string.Join(", ", System.Linq.Enumerable.Select(decimalSequence, item => item.ToString(CultureInfo.InvariantCulture)))}]";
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
            if (type is not null && TypeNameHelper.BuiltInTypeNames.TryGetValue(type, out string? builtInAlias))
            {
                return builtInAlias;
            }

            if (BuiltInTypeNameAliases.TryGetValue(value, out string? alias))
            {
                return alias;
            }

            if (type is not null)
            {
                return string.IsNullOrWhiteSpace(type.FullName) ? type.Name.RemoveNamespace() : type.FullName.RemoveNamespace();
            }

            return value.RemoveNamespace();
        }

        /// <summary>
        /// Get full type name with full namespace names
        /// </summary>
        /// <param name="type">Type. May be generic or nullable</param>
        /// <param name="isShowGenericPart">Whether to include generic type arguments.</param>
        /// <param name="genericArgumentFormatter">Optional formatter for generic type arguments.</param>
        /// <returns>Full type name, fully qualified namespaces</returns>
        public static string TypeName(this Type type, bool isShowGenericPart = true, Func<string, string>? genericArgumentFormatter = null)
        {
            var first = true;
            var nullableType = Nullable.GetUnderlyingType(type);

            if (nullableType != null)
            {
                return nullableType.TypeName(isShowGenericPart, genericArgumentFormatter) + "?";
            }

            if (!(type.IsGenericType && type.Name.Contains('`')))
            {
                return GetAliases(type.Name, type);
            }

            StringBuilder stringBuilder = new(type.Name.Substring(0, type.Name.IndexOf('`')));

            if (isShowGenericPart)
            {
                stringBuilder.Append(genericArgumentFormatter is not null ? "&lt;" : "<");

                foreach (var t in type.GetGenericArguments())
                {
                    if (!first)
                    {
                        stringBuilder.Append(", ");
                    }

                    string typeName = t.TypeName();

                    if (genericArgumentFormatter is not null)
                    {
                        typeName = genericArgumentFormatter(typeName);
                    }

                    stringBuilder.Append(typeName);

                    first = false;
                }

                stringBuilder.Append(genericArgumentFormatter is not null ? "&gt;" : ">");
            }

            // Return result
            return stringBuilder.ToString();
        }

        public static string RemoveNamespace(this string value)
        {
            int lastDotIndex = value.LastIndexOf('.');
            return lastDotIndex >= 0 ? value[(lastDotIndex + 1)..] : value;
        }

        public static (string enumName, string enumItemName) RemoveNamespaceFromEnumValue(this string value)
        {
            int lastDotIndex = value.LastIndexOf('.');
            if (lastDotIndex <= 0)
            {
                return (string.Empty, value);
            }

            int secondLastDotIndex = value.LastIndexOf('.', lastDotIndex - 1);
            string enumName = secondLastDotIndex >= 0
                ? value[(secondLastDotIndex + 1)..lastDotIndex]
                : value[..lastDotIndex];
            string enumItemName = value[(lastDotIndex + 1)..];

            return (enumName, enumItemName);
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
                stringBuilder.Append(type.TypeName(genericArgumentFormatter: CreateLink));
                stringBuilder.Append(' ');
            }

            // Return final result
            return stringBuilder.ToString();
        }

        public static string CreateLink(this string name)
        {
            string trimmed = name.Trim();
            bool isNullable = trimmed.EndsWith('?');
            string routeName = isNullable ? trimmed[..^1] : trimmed;

            if (routeName is "string" or "bool" or "int" or "long" or "float" or "double" or "decimal" or "void" or "object" or "byte[]"
                or "short" or "ushort" or "uint" or "ulong" or "byte" or "sbyte" or "char" or "nint" or "nuint")
            {
                return $"<code>{WebUtility.HtmlEncode(trimmed)}</code>";
            }

            if (ExternalTypeLinks.TryGetValue(routeName, out string? externalHref))
            {
                return FormatTypeLink(externalHref, trimmed);
            }

            if (trimmed.IndexOf('<') < 0)
            {
                return FormatTypeLink($"api/{routeName}", trimmed);
            }

            // Split the input string by angle brackets '<' and '>'
            string[] parts = trimmed.Split('<', '>');

            // Get the first word inside the angle brackets
            if (parts.Length > 1)
            {
                string firstWord = parts[1].Trim();

                StringBuilder stringBuilder = new();
                stringBuilder.Append(CreateLink(parts[0]));
                stringBuilder.Append('<');
                stringBuilder.Append(CreateLink(firstWord));
                stringBuilder.Append('>');

                return stringBuilder.ToString();
            }

            return FormatTypeLink($"api/{trimmed}", trimmed);
        }

        public static string FormatTypeLink(string href, string displayText)
        {
            string encodedHref = WebUtility.HtmlEncode(href);
            string encodedDisplayText = WebUtility.HtmlEncode(displayText);
            return $"<a target=\"_blank\" rel=\"noopener noreferrer\" style=\"color: var(--mud-palette-primary);\" href=\"{encodedHref}\">{encodedDisplayText}</a>";
        }
    }
}

