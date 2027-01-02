#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;

namespace Cropper.Blazor.Client.Compiler.Reflection
{
    public static partial class XmlDocumentationExtension
    {
        private const string DisposeAsyncFallbackDoc =
            "<summary>Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources asynchronously.</summary>";

        private const string DisposeFallbackDoc =
            "<summary>Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.</summary>";

        private const BindingFlags DeclaredAllMembersFlags =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private const BindingFlags DeclaredInstanceMembersFlags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static readonly object AssemblyLoadLock = new();
        private static readonly ConcurrentDictionary<Assembly, byte> LoadedAssemblies = new();
        private static readonly ConcurrentDictionary<string, string> LoadedXmlDocumentation = new(StringComparer.Ordinal);

        [GeneratedRegex("`.*")]
        private static partial Regex GenericBacktickSuffixRegex();

        [GeneratedRegex(@"`\d+")]
        private static partial Regex GenericArityRegex();

        [GeneratedRegex(@"\[.*\]")]
        private static partial Regex BracketedSuffixRegex();

        [GeneratedRegex(@"<param name=""([^""]*)"">.*?</param>")]
        private static partial Regex ParamElementRegex();

        [GeneratedRegex(@"<inheritdoc(?:\s+cref=""([^""]*)"")?\s*(?:/>|>\s*</inheritdoc>)", RegexOptions.Singleline)]
        private static partial Regex InheritDocRegex();

        public static IEnumerable<PropertyInfo> GetPropertyInfosWithAttribute<TAttribute>(this Type type)
            where TAttribute : Attribute
        {
            foreach (var propertyInfo in GetPropertyInfos(type))
            {
                if (propertyInfo.IsDefined(typeof(TAttribute), true))
                {
                    yield return propertyInfo;
                }
            }
        }

        public static IEnumerable<PropertyInfo> GetPropertyInfos(this Type type) => type.GetProperties(
                BindingFlags.Instance |
                BindingFlags.Static |
                BindingFlags.Public);

        /// <summary>Gets the file path of an assembly.</summary>
        /// <param name="assembly">The assembly to get the file path of.</param>
        /// <returns>The file path of the assembly.</returns>
        public static string? GetDirectoryPath(this Assembly assembly)
        {
            var codeBase = "file://" + assembly.Location;
            var uri = new UriBuilder(codeBase);
            var path = Uri.UnescapeDataString(uri.Path);
            return Path.GetDirectoryName(path);
        }

        #region System.Type.ConvertToCSharpSource

        /// <summary>Converts a <see cref="Type"/> into a <see cref="string"/> as it would appear in C# source code.</summary>
        /// <param name="type">The <see cref="Type"/> to convert to a <see cref="string"/>.</param>
        /// <param name="showGenericParameters">If the generic parameters are the generic types, whether they should be shown or not.</param>
        /// <returns>The <see cref="string"/> as the <see cref="Type"/> would appear in C# source code.</returns>
        public static string ConvertToCSharpSource(this Type type, bool showGenericParameters = false)
        {
            var genericParameters = new Queue<Type>();
            foreach (var x in type.GetGenericArguments())
            {
                genericParameters.Enqueue(x);
            }

            return ConvertToCsharpSource(type);

            string ConvertToCsharpSource(Type currentType)
            {
                ArgumentNullException.ThrowIfNull(currentType);
                var result = currentType.IsNested && currentType.DeclaringType is not null
                    ? ConvertToCsharpSource(currentType.DeclaringType) + "."
                    : "";
                result += GenericBacktickSuffixRegex().Replace(currentType.Name, string.Empty);
                if (currentType.IsGenericType)
                {
                    result += "<";
                    var firstIteration = true;
                    foreach (var _ in currentType.GetGenericArguments())
                    {
                        if (genericParameters.Count <= 0)
                        {
                            break;
                        }
                        var correctGeneric = genericParameters.Dequeue();
                        result += (firstIteration ? string.Empty : ",") +
                            (correctGeneric.IsGenericParameter
                            ? showGenericParameters ? (firstIteration ? string.Empty : " ") + correctGeneric.Name : string.Empty
                            : (firstIteration ? string.Empty : " ") + correctGeneric.ConvertToCSharpSource());
                        firstIteration = false;
                    }
                    result += ">";
                }
                return result;
            }
        }

        #endregion

        #region XML Code Documentation

        public static void LoadXmlDocumentation(Assembly assembly)
        {
            if (LoadedAssemblies.ContainsKey(assembly))
            {
                return;
            }

            lock (AssemblyLoadLock)
            {
                if (LoadedAssemblies.ContainsKey(assembly))
                {
                    return;
                }

                string xmlFilePath;
                var directoryPath = assembly.GetDirectoryPath();
                if (!string.IsNullOrEmpty(directoryPath))
                {
                    xmlFilePath = Path.Combine(directoryPath, assembly.GetName().Name + ".xml");
                }
                else
                {
                    xmlFilePath = assembly.GetName().Name + ".xml";
                }

                if (File.Exists(xmlFilePath))
                {
                    using var streamReader = new StreamReader(xmlFilePath);
                    LoadXmlDocumentation(streamReader);
                }

                LoadedAssemblies.TryAdd(assembly, 0);
            }
        }

        /// <summary>Loads the XML code documentation into memory so it can be accessed by extension methods on reflection types.</summary>
        /// <param name="xmlDocumentation">The content of the XML code documentation.</param>
        public static void LoadXmlDocumentation(string xmlDocumentation)
        {
            using var stringReader = new StringReader(xmlDocumentation);
            LoadXmlDocumentation(stringReader);
        }

        /// <summary>Loads the XML code documentation into memory so it can be accessed by extension methods on reflection types.</summary>
        /// <param name="textReader">The text reader to process in an XmlReader.</param>
        public static void LoadXmlDocumentation(TextReader textReader)
        {
            using var xmlReader = XmlReader.Create(textReader);
            while (xmlReader.Read())
            {
                if (xmlReader.NodeType == XmlNodeType.Element && xmlReader.Name == "member")
                {
                    var rawName = xmlReader["name"];
                    if (!string.IsNullOrEmpty(rawName))
                    {
                        LoadedXmlDocumentation[rawName] = xmlReader.ReadInnerXml();
                    }
                }
            }
        }

        /// <summary>Clears the currently loaded XML documentation.</summary>
        public static void ClearXmlDocumentation()
        {
            lock (AssemblyLoadLock)
            {
                LoadedAssemblies.Clear();
                LoadedXmlDocumentation.Clear();
            }
        }

        /// <summary>Gets the XML documentation on a type.</summary>
        /// <param name="type">The type to get the XML documentation of.</param>
        /// <returns>The XML documentation on the type.</returns>
        /// <remarks>The XML documentation must be loaded into memory for this function to work.</remarks>
        public static string? GetDocumentation(this Type type)
        {
            return GetDocumentationInternal(type, new HashSet<string>(StringComparer.Ordinal));
        }

        private static string? GetDocumentationInternal(Type type, HashSet<string> visitedKeys)
        {
            Type normalizedType = type.IsGenericType && !type.IsGenericTypeDefinition
                ? type.GetGenericTypeDefinition()
                : type;

            LoadXmlDocumentation(normalizedType.Assembly);
            string key = "T:" + XmlDocumentationKeyHelper(normalizedType.FullName, null);
            if (!visitedKeys.Add(key))
            {
                return null;
            }

            LoadedXmlDocumentation.TryGetValue(key, out string? documentation);
            if (documentation is null || !ContainsInheritDoc(documentation))
            {
                return documentation;
            }

            return ResolveInheritDoc(
                documentation,
                visitedKeys,
                () => ResolveInheritedTypeDocumentation(type, visitedKeys),
                null);
        }

        /// <summary>Gets the XML documentation on a method.</summary>
        /// <param name="methodInfo">The method to get the XML documentation of.</param>
        /// <param name="isProperty">Whether the method represents a property accessor.</param>
        /// <returns>The XML documentation on the method.</returns>
        /// <remarks>The XML documentation must be loaded into memory for this function to work.</remarks>
        public static string? GetDocumentation(this MethodInfo methodInfo, bool isProperty = false)
        {
            return GetDocumentationInternal(methodInfo, isProperty, new HashSet<string>(StringComparer.Ordinal));
        }

        private static string? GetDocumentationInternal(MethodInfo methodInfo, bool isProperty, HashSet<string> visitedKeys)
        {
            if (methodInfo.DeclaringType is null)
            {
                return null;
            }

            MethodInfo lookupMethod = NormalizeDeclaringTypeMethod(methodInfo);
            Type declaringType = lookupMethod.DeclaringType!;

            LoadXmlDocumentation(declaringType.Assembly);

            string memberNameString = lookupMethod.Name.StartsWith("get_", StringComparison.Ordinal)
                ? lookupMethod.Name[4..]
                : lookupMethod.Name;
            Type? conversionReturnType = lookupMethod.Name is "op_Implicit" or "op_Explicit"
                ? lookupMethod.ReturnType
                : null;

            string key = BuildMethodDocumentationKey(
                declaringType,
                isProperty ? "P:" : "M:",
                memberNameString,
                lookupMethod.GetGenericArguments(),
                lookupMethod.GetParameters(),
                conversionReturnType);

            if (!visitedKeys.Add(key))
            {
                return null;
            }

            LoadedXmlDocumentation.TryGetValue(key, out string? documentation);
            if (documentation is null)
            {
                return GetFrameworkFallbackDocumentation(methodInfo);
            }

            if (!ContainsInheritDoc(documentation))
            {
                return documentation;
            }

            return ResolveInheritDoc(
                documentation,
                visitedKeys,
                () => ResolveInheritedMethodDocumentation(methodInfo, isProperty, visitedKeys),
                GetFrameworkFallbackDocumentation(methodInfo));
        }

        /// <summary>Gets the XML documentation on a constructor.</summary>
        /// <param name="constructorInfo">The constructor to get the XML documentation of.</param>
        /// <returns>The XML documentation on the constructor.</returns>
        /// <remarks>The XML documentation must be loaded into memory for this function to work.</remarks>
        public static string? GetDocumentation(this ConstructorInfo constructorInfo)
        {
            return GetDocumentationInternal(constructorInfo, new HashSet<string>(StringComparer.Ordinal));
        }

        private static string? GetDocumentationInternal(ConstructorInfo constructorInfo, HashSet<string> visitedKeys)
        {
            if (constructorInfo.DeclaringType is null)
            {
                return null;
            }

            ConstructorInfo lookupConstructor = NormalizeDeclaringTypeConstructor(constructorInfo);
            Type declaringType = lookupConstructor.DeclaringType!;

            LoadXmlDocumentation(declaringType.Assembly);

            string key = BuildMethodDocumentationKey(
                declaringType,
                "M:",
                "#ctor",
                Type.EmptyTypes,
                lookupConstructor.GetParameters());

            if (!visitedKeys.Add(key))
            {
                return null;
            }

            LoadedXmlDocumentation.TryGetValue(key, out string? documentation);
            if (documentation is null || !ContainsInheritDoc(documentation))
            {
                return documentation;
            }

            return ResolveInheritDoc(
                documentation,
                visitedKeys,
                () => ResolveInheritedConstructorDocumentation(constructorInfo, visitedKeys),
                null);
        }

        private static IReadOnlyDictionary<string, int> CreateGenericArgumentMap(Type[] genericArguments)
        {
            if (genericArguments.Length == 0)
            {
                return FrozenDictionary<string, int>.Empty;
            }

            Dictionary<string, int> map = new(genericArguments.Length, StringComparer.Ordinal);
            for (int i = 0; i < genericArguments.Length; i++)
            {
                map[genericArguments[i].Name] = i;
            }

            return map;
        }

        private static string BuildMethodDocumentationKey(
            Type declaringType,
            string memberTypePrefix,
            string memberNameString,
            Type[] methodGenericArguments,
            ParameterInfo[] parameterInfos,
            Type? conversionReturnType = null)
        {
            IReadOnlyDictionary<string, int> typeGenericMap = CreateGenericArgumentMap(declaringType.GetGenericArguments());
            IReadOnlyDictionary<string, int> methodGenericMap = CreateGenericArgumentMap(methodGenericArguments);

            string declarationTypeString = GetXmlDocumentationFormattedString(declaringType, false, typeGenericMap, methodGenericMap);
            string methodGenericArgumentsString = methodGenericMap.Count > 0
                ? "``" + methodGenericMap.Count
                : string.Empty;
            string parametersString = parameterInfos.Length > 0
                ? "(" + string.Join(",", parameterInfos.Select(x => GetXmlDocumentationFormattedString(x.ParameterType, true, typeGenericMap, methodGenericMap))) + ")"
                : string.Empty;

            string key =
                memberTypePrefix +
                declarationTypeString +
                "." +
                memberNameString +
                methodGenericArgumentsString +
                parametersString;

            if (conversionReturnType is not null)
            {
                key += "~" + GetXmlDocumentationFormattedString(conversionReturnType, true, typeGenericMap, methodGenericMap);
            }

            return key;
        }

        public static string GetXmlDocumentationFormattedString(
            Type type,
            bool isMethodParameter,
            IReadOnlyDictionary<string, int> typeGenericMap,
            IReadOnlyDictionary<string, int> methodGenericMap)
        {
            if (type.IsGenericParameter)
            {
                return methodGenericMap.TryGetValue(type.Name, out var methodIndex)
                    ? "``" + methodIndex
                    : "`" + typeGenericMap[type.Name];
            }
            else if (type.HasElementType && type.GetElementType() is { } elementType)
            {
                var elementTypeString = GetXmlDocumentationFormattedString(
                    elementType,
                    isMethodParameter,
                    typeGenericMap,
                    methodGenericMap);

                if (type.IsPointer)
                {
                    return elementTypeString + "*";
                }
                else if (type.IsArray)
                {
                    var rank = type.GetArrayRank();
                    var arrayDimensionsString = rank > 1
                        ? "[" + string.Join(",", Enumerable.Repeat("0:", rank)) + "]"
                        : "[]";
                    return elementTypeString + arrayDimensionsString;
                }
                else if (type.IsByRef)
                {
                    return elementTypeString + "@";
                }
                else
                {
                    throw new NotSupportedException(
                        $"{nameof(GetXmlDocumentationFormattedString)} encountered an unhandled element type '{type.FullName}'.");
                }
            }
            else
            {
                var prefaceString = type.IsNested && type.DeclaringType is not null
                    ? GetXmlDocumentationFormattedString(
                        type.DeclaringType,
                        isMethodParameter,
                        typeGenericMap,
                        methodGenericMap) + "."
                    : type.Namespace + ".";

                string typeNameString = isMethodParameter
                    ? GenericArityRegex().Replace(type.Name, string.Empty)
                    : type.Name;

                var genericArgumentsString = type.IsGenericType && isMethodParameter
                    ? "{" + string.Join(",",
                        type.GetGenericArguments().Select(argument =>
                            GetXmlDocumentationFormattedString(
                                argument,
                                isMethodParameter,
                                typeGenericMap,
                                methodGenericMap))
                        ) + "}"
                    : string.Empty;

                return prefaceString + typeNameString + genericArgumentsString;
            }
        }

        /// <summary>Gets the XML documentation on a property.</summary>
        /// <param name="propertyInfo">The property to get the XML documentation of.</param>
        /// <returns>The XML documentation on the property.</returns>
        /// <remarks>The XML documentation must be loaded into memory for this function to work.</remarks>
        public static string? GetDocumentation(this PropertyInfo propertyInfo)
        {
            return GetDocumentationInternal(propertyInfo, new HashSet<string>(StringComparer.Ordinal));
        }

        private static string? GetDocumentationInternal(PropertyInfo propertyInfo, HashSet<string> visitedKeys)
        {
            if (propertyInfo.DeclaringType is null)
            {
                return null;
            }

            Type declaringType = propertyInfo.DeclaringType.IsGenericType && !propertyInfo.DeclaringType.IsGenericTypeDefinition
                ? propertyInfo.DeclaringType.GetGenericTypeDefinition()
                : propertyInfo.DeclaringType;

            LoadXmlDocumentation(declaringType.Assembly);
            string key = "P:" + XmlDocumentationKeyHelper(declaringType.FullName, propertyInfo.Name);
            if (!visitedKeys.Add(key))
            {
                return null;
            }

            LoadedXmlDocumentation.TryGetValue(key, out string? documentation);
            if (documentation is null || !ContainsInheritDoc(documentation))
            {
                return documentation;
            }

            return ResolveInheritDoc(
                documentation,
                visitedKeys,
                () => ResolveInheritedPropertyDocumentation(propertyInfo, visitedKeys),
                null);
        }

        /// <summary>Gets the XML documentation on a enum.</summary>
        /// <param name="fieldInfo">The enum to get the XML documentation of.</param>
        /// <returns>The XML documentation on the enum.</returns>
        /// <remarks>The XML documentation must be loaded into memory for this function to work.</remarks>
        public static string? GetDocumentation(this Enum fieldInfo)
        {
            Type type = fieldInfo.GetType();
            LoadXmlDocumentation(type.Assembly);
            var key = "F:" + XmlDocumentationKeyHelper(type.FullName, fieldInfo.ToString());
            LoadedXmlDocumentation.TryGetValue(key, out var documentation);
            return documentation;
        }

        /// <summary>Gets the XML documentation on a field.</summary>
        /// <param name="fieldInfo">The field to get the XML documentation of.</param>
        /// <returns>The XML documentation on the field.</returns>
        /// <remarks>The XML documentation must be loaded into memory for this function to work.</remarks>
        public static string? GetDocumentation(this FieldInfo fieldInfo)
        {
            if (fieldInfo.DeclaringType is null)
            {
                return null;
            }

            LoadXmlDocumentation(fieldInfo.DeclaringType.Assembly);
            var key = "F:" + XmlDocumentationKeyHelper(fieldInfo.DeclaringType.FullName, fieldInfo.Name);
            LoadedXmlDocumentation.TryGetValue(key, out var documentation);
            return documentation;
        }

        /// <summary>Gets the XML documentation on an event.</summary>
        /// <param name="eventInfo">The event to get the XML documentation of.</param>
        /// <returns>The XML documentation on the event.</returns>
        /// <remarks>The XML documentation must be loaded into memory for this function to work.</remarks>
        public static string? GetDocumentation(this EventInfo eventInfo)
        {
            return GetDocumentationInternal(eventInfo, new HashSet<string>(StringComparer.Ordinal));
        }

        private static string? GetDocumentationInternal(EventInfo eventInfo, HashSet<string> visitedKeys)
        {
            if (eventInfo.DeclaringType is null)
            {
                return null;
            }

            Type declaringType = eventInfo.DeclaringType.IsGenericType && !eventInfo.DeclaringType.IsGenericTypeDefinition
                ? eventInfo.DeclaringType.GetGenericTypeDefinition()
                : eventInfo.DeclaringType;

            LoadXmlDocumentation(declaringType.Assembly);
            string key = "E:" + XmlDocumentationKeyHelper(declaringType.FullName, eventInfo.Name);
            if (!visitedKeys.Add(key))
            {
                return null;
            }

            LoadedXmlDocumentation.TryGetValue(key, out string? documentation);
            if (documentation is null || !ContainsInheritDoc(documentation))
            {
                return documentation;
            }

            return ResolveInheritDoc(
                documentation,
                visitedKeys,
                () => ResolveInheritedEventDocumentation(eventInfo, visitedKeys),
                null);
        }

        private static bool ContainsInheritDoc(string documentation) =>
            documentation.Contains("<inheritdoc", StringComparison.Ordinal);

        private static string? ResolveInheritDoc(
            string documentation,
            HashSet<string> visitedKeys,
            Func<string?> implicitResolver,
            string? fallbackDocumentation)
        {
            string resolved = InheritDocRegex().Replace(documentation, match =>
            {
                string explicitCref = match.Groups[1].Value.Trim();
                if (!string.IsNullOrEmpty(explicitCref))
                {
                    string? explicitDoc = ResolveExplicitCref(explicitCref, visitedKeys);
                    if (!string.IsNullOrWhiteSpace(explicitDoc))
                    {
                        return explicitDoc;
                    }
                }
                else
                {
                    string? implicitDoc = implicitResolver();
                    if (!string.IsNullOrWhiteSpace(implicitDoc))
                    {
                        return implicitDoc;
                    }
                }

                return fallbackDocumentation ?? string.Empty;
            });

            return string.IsNullOrWhiteSpace(resolved) ? fallbackDocumentation : resolved;
        }

        private static string? ResolveExplicitCref(string cref, HashSet<string> visitedKeys)
        {
            if (!visitedKeys.Add(cref))
            {
                return null;
            }

            if (LoadedXmlDocumentation.TryGetValue(cref, out string? targetDocumentation))
            {
                if (!ContainsInheritDoc(targetDocumentation))
                {
                    return targetDocumentation;
                }

                return ResolveInheritDoc(targetDocumentation, visitedKeys, static () => null, GetFrameworkFallbackByCref(cref));
            }

            return GetFrameworkFallbackByCref(cref);
        }

        private static string? ResolveInheritedTypeDocumentation(Type type, HashSet<string> visitedKeys)
        {
            Type? baseType = type.BaseType;
            while (baseType is not null && baseType != typeof(object))
            {
                string? baseDoc = GetDocumentationInternal(baseType, visitedKeys);
                if (!string.IsNullOrWhiteSpace(baseDoc))
                {
                    return baseDoc;
                }

                baseType = baseType.BaseType;
            }

            foreach (Type iface in type.GetInterfaces())
            {
                string? ifaceDoc = GetDocumentationInternal(iface, visitedKeys);
                if (!string.IsNullOrWhiteSpace(ifaceDoc))
                {
                    return ifaceDoc;
                }
            }

            return null;
        }

        private static string? ResolveInheritedMethodDocumentation(MethodInfo methodInfo, bool isProperty, HashSet<string> visitedKeys)
        {
            Type? declaringType = methodInfo.DeclaringType;
            if (declaringType is null || methodInfo.IsStatic)
            {
                return null;
            }

            // 1. Walk base class chain first.
            Type? baseType = declaringType.BaseType;
            while (baseType is not null && baseType != typeof(object))
            {
                foreach (MethodInfo candidate in baseType.GetMethods(DeclaredInstanceMembersFlags))
                {
                    if (MethodSignatureMatches(candidate, methodInfo))
                    {
                        string? baseDoc = GetDocumentationInternal(candidate, isProperty, visitedKeys);
                        if (!string.IsNullOrWhiteSpace(baseDoc))
                        {
                            return baseDoc;
                        }
                    }
                }

                baseType = baseType.BaseType;
            }

            // 2. Walk implemented / inherited interfaces.
            if (declaringType.IsInterface || declaringType.IsGenericTypeDefinition || declaringType.ContainsGenericParameters)
            {
                foreach (Type iface in declaringType.GetInterfaces())
                {
                    foreach (MethodInfo candidate in iface.GetMethods(DeclaredInstanceMembersFlags))
                    {
                        if (MethodSignatureMatches(candidate, methodInfo))
                        {
                            string? ifaceDoc = GetDocumentationInternal(candidate, isProperty, visitedKeys);
                            if (!string.IsNullOrWhiteSpace(ifaceDoc))
                            {
                                return ifaceDoc;
                            }
                        }
                    }
                }

                return null;
            }

            MethodInfo baseDefinition = methodInfo.GetBaseDefinition();
            foreach (Type iface in declaringType.GetInterfaces())
            {
                InterfaceMapping map = declaringType.GetInterfaceMap(iface);
                for (int i = 0; i < map.TargetMethods.Length; i++)
                {
                    MethodInfo targetMethod = map.TargetMethods[i];
                    if (MethodHandleEquals(targetMethod, methodInfo) ||
                        MethodHandleEquals(targetMethod.GetBaseDefinition(), baseDefinition))
                    {
                        string? ifaceDoc = GetDocumentationInternal(map.InterfaceMethods[i], isProperty, visitedKeys);
                        if (!string.IsNullOrWhiteSpace(ifaceDoc))
                        {
                            return ifaceDoc;
                        }
                    }
                }
            }

            return null;
        }

        private static string? ResolveInheritedPropertyDocumentation(PropertyInfo propertyInfo, HashSet<string> visitedKeys)
        {
            Type? declaringType = propertyInfo.DeclaringType;
            if (declaringType is null)
            {
                return null;
            }

            ParameterInfo[] targetIndexParams = propertyInfo.GetIndexParameters();

            Type? baseType = declaringType.BaseType;
            while (baseType is not null && baseType != typeof(object))
            {
                foreach (PropertyInfo candidate in baseType.GetProperties(DeclaredInstanceMembersFlags))
                {
                    if (PropertySignatureMatches(candidate, propertyInfo.Name, targetIndexParams))
                    {
                        string? baseDoc = GetDocumentationInternal(candidate, visitedKeys);
                        if (!string.IsNullOrWhiteSpace(baseDoc))
                        {
                            return baseDoc;
                        }
                    }
                }

                baseType = baseType.BaseType;
            }

            foreach (Type iface in declaringType.GetInterfaces())
            {
                foreach (PropertyInfo candidate in iface.GetProperties(DeclaredInstanceMembersFlags))
                {
                    if (PropertySignatureMatches(candidate, propertyInfo.Name, targetIndexParams))
                    {
                        string? ifaceDoc = GetDocumentationInternal(candidate, visitedKeys);
                        if (!string.IsNullOrWhiteSpace(ifaceDoc))
                        {
                            return ifaceDoc;
                        }
                    }
                }
            }

            return null;
        }

        private static string? ResolveInheritedEventDocumentation(EventInfo eventInfo, HashSet<string> visitedKeys)
        {
            Type? declaringType = eventInfo.DeclaringType;
            if (declaringType is null)
            {
                return null;
            }

            Type? baseType = declaringType.BaseType;
            while (baseType is not null && baseType != typeof(object))
            {
                EventInfo? candidate = baseType.GetEvent(eventInfo.Name, DeclaredInstanceMembersFlags);
                if (candidate is not null)
                {
                    string? baseDoc = GetDocumentationInternal(candidate, visitedKeys);
                    if (!string.IsNullOrWhiteSpace(baseDoc))
                    {
                        return baseDoc;
                    }
                }

                baseType = baseType.BaseType;
            }

            foreach (Type iface in declaringType.GetInterfaces())
            {
                EventInfo? candidate = iface.GetEvent(eventInfo.Name, DeclaredInstanceMembersFlags);
                if (candidate is not null)
                {
                    string? ifaceDoc = GetDocumentationInternal(candidate, visitedKeys);
                    if (!string.IsNullOrWhiteSpace(ifaceDoc))
                    {
                        return ifaceDoc;
                    }
                }
            }

            return null;
        }

        private static string? ResolveInheritedConstructorDocumentation(ConstructorInfo constructorInfo, HashSet<string> visitedKeys)
        {
            Type? declaringType = constructorInfo.DeclaringType;
            if (declaringType is null)
            {
                return null;
            }

            ParameterInfo[] targetParameters = constructorInfo.GetParameters();
            Type? baseType = declaringType.BaseType;
            while (baseType is not null && baseType != typeof(object))
            {
                foreach (ConstructorInfo candidate in baseType.GetConstructors(DeclaredInstanceMembersFlags))
                {
                    if (ParameterListsMatch(candidate.GetParameters(), targetParameters))
                    {
                        string? baseDoc = GetDocumentationInternal(candidate, visitedKeys);
                        if (!string.IsNullOrWhiteSpace(baseDoc))
                        {
                            return baseDoc;
                        }
                    }
                }

                baseType = baseType.BaseType;
            }

            return null;
        }

        private static string? GetFrameworkFallbackDocumentation(MethodInfo methodInfo)
        {
            if (methodInfo.GetParameters().Length != 0)
            {
                return null;
            }

            if (methodInfo.Name == nameof(IAsyncDisposable.DisposeAsync) && methodInfo.ReturnType == typeof(ValueTask))
            {
                return DisposeAsyncFallbackDoc;
            }

            if (methodInfo.Name == nameof(IDisposable.Dispose) && methodInfo.ReturnType == typeof(void))
            {
                return DisposeFallbackDoc;
            }

            return null;
        }

        private static string? GetFrameworkFallbackByCref(string cref) => cref switch
        {
            "M:System.IAsyncDisposable.DisposeAsync" => DisposeAsyncFallbackDoc,
            "M:System.IDisposable.Dispose" => DisposeFallbackDoc,
            _ => null
        };

        private static MethodInfo NormalizeDeclaringTypeMethod(MethodInfo methodInfo)
        {
            MethodInfo normalized = methodInfo.IsGenericMethod && !methodInfo.IsGenericMethodDefinition
                ? methodInfo.GetGenericMethodDefinition()
                : methodInfo;

            if (normalized.DeclaringType is { IsGenericType: true, IsGenericTypeDefinition: false } closedType)
            {
                Type genericDef = closedType.GetGenericTypeDefinition();
                MethodInfo? defMethod = genericDef
                    .GetMethods(DeclaredAllMembersFlags)
                    .FirstOrDefault(m => m.MetadataToken == normalized.MetadataToken);

                if (defMethod is not null)
                {
                    return defMethod;
                }
            }

            return normalized;
        }

        private static ConstructorInfo NormalizeDeclaringTypeConstructor(ConstructorInfo constructorInfo)
        {
            if (constructorInfo.DeclaringType is { IsGenericType: true, IsGenericTypeDefinition: false } closedType)
            {
                Type genericDef = closedType.GetGenericTypeDefinition();
                ConstructorInfo? defCtor = genericDef
                    .GetConstructors(DeclaredAllMembersFlags)
                    .FirstOrDefault(c => c.MetadataToken == constructorInfo.MetadataToken);

                if (defCtor is not null)
                {
                    return defCtor;
                }
            }

            return constructorInfo;
        }

        private static bool MethodHandleEquals(MethodInfo left, MethodInfo right) =>
            left == right || (left.MetadataToken == right.MetadataToken && left.Module == right.Module);

        private static bool MethodSignatureMatches(MethodInfo candidate, MethodInfo target)
        {
            if (!string.Equals(candidate.Name, target.Name, StringComparison.Ordinal))
            {
                return false;
            }

            if (candidate.GetGenericArguments().Length != target.GetGenericArguments().Length)
            {
                return false;
            }

            return ParameterListsMatch(candidate.GetParameters(), target.GetParameters());
        }

        private static bool PropertySignatureMatches(PropertyInfo candidate, string targetName, ParameterInfo[] targetIndexParams) =>
            string.Equals(candidate.Name, targetName, StringComparison.Ordinal) &&
            ParameterListsMatch(candidate.GetIndexParameters(), targetIndexParams);

        private static bool ParameterListsMatch(ParameterInfo[] candidateParams, ParameterInfo[] targetParams)
        {
            if (candidateParams.Length != targetParams.Length)
            {
                return false;
            }

            for (int i = 0; i < candidateParams.Length; i++)
            {
                if (!ParameterTypeMatches(candidateParams[i].ParameterType, targetParams[i].ParameterType))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool ParameterTypeMatches(Type candidateType, Type targetType)
        {
            if (candidateType == targetType)
            {
                return true;
            }

            if (candidateType.IsGenericParameter || targetType.IsGenericParameter)
            {
                if (candidateType.IsGenericParameter && targetType.IsGenericParameter)
                {
                    return candidateType.GenericParameterPosition == targetType.GenericParameterPosition &&
                        candidateType.IsGenericMethodParameter == targetType.IsGenericMethodParameter;
                }

                return candidateType.IsGenericTypeParameter || targetType.IsGenericTypeParameter;
            }

            if (candidateType.HasElementType && targetType.HasElementType)
            {
                return candidateType.IsArray == targetType.IsArray &&
                    candidateType.IsByRef == targetType.IsByRef &&
                    candidateType.IsPointer == targetType.IsPointer &&
                    (!candidateType.IsArray || candidateType.GetArrayRank() == targetType.GetArrayRank()) &&
                    candidateType.GetElementType() is { } candidateElement &&
                    targetType.GetElementType() is { } targetElement &&
                    ParameterTypeMatches(candidateElement, targetElement);
            }

            if (candidateType.IsGenericType && targetType.IsGenericType)
            {
                if (candidateType.GetGenericTypeDefinition() != targetType.GetGenericTypeDefinition())
                {
                    return false;
                }

                Type[] candidateArgs = candidateType.GetGenericArguments();
                Type[] targetArgs = targetType.GetGenericArguments();
                if (candidateArgs.Length != targetArgs.Length)
                {
                    return false;
                }

                for (int i = 0; i < candidateArgs.Length; i++)
                {
                    if (!ParameterTypeMatches(candidateArgs[i], targetArgs[i]))
                    {
                        return false;
                    }
                }

                return true;
            }

            return false;
        }

        public static string XmlDocumentationKeyHelper(string? typeFullNameString, string? memberNameString)
        {
            var key = BracketedSuffixRegex().Replace(typeFullNameString ?? string.Empty, string.Empty).Replace('+', '.');
            if (memberNameString is not null)
            {
                key += "." + memberNameString;
            }
            return key;
        }

        /// <summary>Gets the XML documentation on a member.</summary>
        /// <param name="memberInfo">The member to get the XML documentation of.</param>
        /// <returns>The XML documentation on the member.</returns>
        /// <remarks>The XML documentation must be loaded into memory for this function to work.</remarks>
        public static string? GetDocumentation(this MemberInfo memberInfo)
        {
            if (memberInfo is FieldInfo fieldInfo)
            {
                return fieldInfo.GetDocumentation();
            }
            else if (memberInfo is PropertyInfo propertyInfo)
            {
                return propertyInfo.GetDocumentation();
            }
            else if (memberInfo is EventInfo eventInfo)
            {
                return eventInfo.GetDocumentation();
            }
            else if (memberInfo is ConstructorInfo constructorInfo)
            {
                return constructorInfo.GetDocumentation();
            }
            else if (memberInfo is MethodInfo methodInfo)
            {
                return methodInfo.GetDocumentation();
            }
            else if (memberInfo is Type type) // + TypeInfo
            {
                return type.GetDocumentation();
            }
            else if (memberInfo.MemberType.HasFlag(MemberTypes.Custom))
            {
                return null;
            }
            else
            {
                throw new NotSupportedException(
                    $"{nameof(GetDocumentation)} encountered an unhandled member type '{memberInfo.GetType().FullName}'.");
            }
        }

        /// <summary>Gets the XML documentation for a parameter.</summary>
        /// <param name="parameterInfo">The parameter to get the XML documentation for.</param>
        /// <returns>The XML documentation of the parameter.</returns>
        public static string? GetDocumentation(this ParameterInfo parameterInfo)
        {
            var memberDocumentation = parameterInfo.Member.GetDocumentation();
            if (memberDocumentation is not null && !string.IsNullOrEmpty(parameterInfo.Name))
            {
                foreach (Match match in ParamElementRegex().Matches(memberDocumentation))
                {
                    if (string.Equals(match.Groups[1].Value, parameterInfo.Name, StringComparison.Ordinal))
                    {
                        return match.Value;
                    }
                }
            }
            return null;
        }

        #endregion
    }
}

