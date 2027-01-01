#nullable enable

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Cropper.Blazor.Client.Compiler.Reflection;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;
using Cropper.Blazor.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using DocMethodInfoExtensions = Cropper.Blazor.Client.Compiler.Reflection.MethodInfoExtensions;

namespace Cropper.Blazor.Client.Compiler
{
    public sealed partial class ApiDocsCompiler
    {
        private const BindingFlags DeclaredPublicMembersFlags =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly;

        private static readonly FrozenSet<string> HiddenMethods = FrozenSet.ToFrozenSet(
        [
            "ToString",
            "GetType",
            "GetHashCode",
            "Equals",
            "SetParametersAsync",
            "ReferenceEquals"
        ], StringComparer.Ordinal);

        private static readonly FrozenSet<Type> ExcludedInternalServices = FrozenSet.ToFrozenSet(
        [
            typeof(CropperJsInterop),
            typeof(BaseJsInterop),
            typeof(UrlImageInterop)
        ]);

        private static readonly FrozenSet<string> AbstractOrBaseTypeNames = FrozenSet.ToFrozenSet(
        [
            "CropperElementBase",
            "CropperReceiverBase",
            "CropperElementOptionsBase",
            "ICropperComponentBase"
        ], StringComparer.Ordinal);

        private static readonly (string RouteKey, string? Group)[] CuratedNavigationOrder =
        [
            // Core
            ("CropperComponent", null),
            ("CropperViewer", null),
            ("CropperState", null),
            ("CroppedCanvasReceiver", null),
            ("ImageReceiver", null),
            // Elements - standalone
            ("CropperCanvas", "Elements"),
            ("CropperImage", "Elements"),
            ("CropperSelection", "Elements"),
            ("CropperShade", "Elements"),
            ("CropperHandle", "Elements"),
            ("CropperGrid", "Elements"),
            ("CropperCrosshair", "Elements"),
            // Data
            ("CropperImageFit", "Data"),
            ("CropperViewerResize", "Data"),
            ("CropperAction", "Data"),
            ("DragMode", "Data"),
            ("CropperComponentType", "Data"),
            ("CropperData", "Data"),
            ("CropperSelectionData", "Data"),
            ("ImageData", "Data"),
            ("ContainerData", "Data"),
            ("CanvasData", "Data"),
            ("CropBoxData", "Data"),
            ("JSEventData", "Data"),
            ("OriginalEvent", "Data"),
            ("CroppedCanvas", "Data"),
            ("ActionEvent", "Data"),
            ("ImageSmoothingQuality", "Data"),
            // Options
            ("Options", "Options"),
            ("CanvasElementOptions", "Options"),
            ("ImageElementOptions", "Options"),
            ("SelectionElementOptions", "Options"),
            ("ShadeElementOptions", "Options"),
            ("HandleElementOptions", "Options"),
            ("ResizeHandleElementOptions", "Options"),
            ("GridElementOptions", "Options"),
            ("CrosshairElementOptions", "Options"),
            ("ViewerElementOptions", "Options"),
            ("GetCroppedCanvasOptions", "Options"),
            ("SelectionLimits", "Options"),
            ("SetCropBoxDataOptions", "Options"),
            ("SetCanvasDataOptions", "Options"),
            ("SetDataOptions", "Options"),
            ("CropperJsInteropOptions", "Options"),
            ("ICropperJsInteropOptions", "Options"),
            // Events
            ("CropEndEvent", "Events"),
            ("CropMoveEvent", "Events"),
            ("CropStartEvent", "Events"),
            ("CropReadyEvent", "Events"),
            ("ZoomEvent", "Events"),
            ("CropEvent", "Events"),
            ("CropperCanvasActionEvent", "Events"),
            ("CropperImageTransformEvent", "Events"),
            ("CropperSelectionChangeEvent", "Events"),
            // Exceptions
            ("ImageProcessingException", "Exceptions"),
            // Services
            (nameof(ICropperJsInterop), "Services"),
            (nameof(IUrlImageInterop), "Services"),
            (nameof(IBaseJsInterop), "Services"),
            // Helpers
            ("CropperShapePresets", "Helpers"),
            ("DataUrlDecoder", "Helpers"),
            ("EnumExtensions", "Helpers"),
            ("ServiceCollectionExtensions", "Helpers")
        ];

        private static readonly string[] NavigationGroupOrder =
        [
            "",
            "Elements",
            "Data",
            "Options",
            "Events",
            "Exceptions",
            "Services",
            "Helpers"
        ];

        private sealed record CompiledTypeLink(
            string DisplayText,
            string? Href,
            bool IsExternal);

        private sealed record CompiledTypeDisplay(
            string DisplayText,
            string HtmlLink,
            bool IsEnum,
            bool ShowEnumTooltip,
            string[] EnumTooltipLines);

        private sealed record CompiledException(
            string TypeName,
            string? Href,
            string DescriptionHtml);

        private sealed record CompiledProperty(
            string Name,
            CompiledTypeDisplay Type,
            string DefaultValue,
            string DescriptionHtml,
            bool IsTwoWay,
            string RemarksHtml,
            CompiledException[] Exceptions,
            string? JsonPropertyName);

        private sealed record CompiledEventCallback(
            string Name,
            string FormattedTypeHtml,
            string DescriptionHtml,
            bool IsTwoWay);

        private sealed record CompiledParameter(
            string TypeHtml,
            string Name,
            string DescriptionHtml);

        private sealed record CompiledConstructor(
            string Signature,
            string WarningSignatureMessage,
            CompiledParameter[] Parameters,
            string DescriptionHtml,
            string RemarksHtml,
            CompiledException[] Exceptions);

        private sealed record CompiledMethod(
            string Signature,
            string WarningSignatureMessage,
            bool IsJsInvokable,
            CompiledParameter[] Parameters,
            string ReturnHtml,
            string DescriptionHtml,
            string RemarksHtml,
            CompiledException[] Exceptions);

        private sealed record CompiledContract(
            string RouteKey,
            string DisplayName,
            string KindName,
            bool IsContract,
            bool IsHelper,
            string Namespace,
            string DeclarationSignature,
            string? PageLinkHref,
            string? PageLinkDescription,
            string DescriptionHtml,
            string RemarksHtml,
            CompiledParameter[] TypeParameters,
            CompiledTypeLink[] InheritanceChain,
            CompiledTypeLink[] ImplementedInterfaces,
            CompiledTypeLink[] DerivedTypes,
            CompiledConstructor[] Constructors,
            CompiledProperty[] Properties,
            bool ShowPropertiesDescription,
            CompiledEventCallback[] EventCallbacks,
            CompiledMethod[] Methods);

        private sealed record NavigationEntry(string RouteKey, string? Group, string Href);

        public bool Execute()
        {
            try
            {
                Assembly assembly = typeof(CropperComponent).Assembly;
                List<Type> exportedTypes = assembly
                    .GetExportedTypes()
                    .Where(ShouldIncludeType)
                    .OrderBy(GetRouteKey, StringComparer.Ordinal)
                    .ToList();

                FrozenSet<string> publishedContractNames = exportedTypes
                    .Select(GetRouteKey)
                    .ToFrozenSet(StringComparer.Ordinal);

                List<CompiledContract> contracts = exportedTypes
                    .Select(type => CompileContract(type, exportedTypes, publishedContractNames))
                    .ToList();

                List<NavigationEntry> navigationEntries = BuildNavigationEntries(exportedTypes);

                string apiDocsCode = GenerateApiDocsCode(contracts, navigationEntries);
                WriteIfChanged(Paths.ApiDocsFilePath, apiDocsCode);

                string sitemapCode = GenerateSitemapCode(navigationEntries);
                WriteIfChanged(Paths.DataContractSitemapFilePath, sitemapCode);

                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine($"Error generating API docs: {e}");
                return false;
            }
        }

        private static bool ShouldIncludeType(Type type)
        {
            if (type.FullName is null || !type.FullName.StartsWith("Cropper.Blazor.", StringComparison.Ordinal))
            {
                return false;
            }

            if (ExcludedInternalServices.Contains(type))
            {
                return false;
            }

            if (type.IsSubclassOf(typeof(Attribute)))
            {
                return false;
            }

            string routeKey = GetRouteKey(type);
            if (routeKey == "TypeInference" ||
                routeKey == "_Imports" ||
                routeKey.StartsWith("EventUtil_", StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }

        private static bool IsAbstractOrBaseType(Type type)
        {
            string routeKey = GetRouteKey(type);
            if (AbstractOrBaseTypeNames.Contains(routeKey))
            {
                return true;
            }

            // Static classes are IsAbstract && IsSealed; non-sealed abstract classes are base types.
            return type.IsAbstract && !type.IsSealed && !type.IsInterface;
        }

        private static string GetRouteKey(Type type)
        {
            int genericSeparatorIndex = type.Name.IndexOf('`');
            return genericSeparatorIndex >= 0 ? type.Name[..genericSeparatorIndex] : type.Name;
        }

        private static List<NavigationEntry> BuildNavigationEntries(List<Type> exportedTypes)
        {
            Dictionary<string, Type> navigableByRouteKey = exportedTypes
                .Where(type => !IsAbstractOrBaseType(type))
                .ToDictionary(GetRouteKey, StringComparer.Ordinal);

            Dictionary<string, List<NavigationEntry>> grouped = NavigationGroupOrder
                .ToDictionary(group => group, _ => new List<NavigationEntry>(), StringComparer.Ordinal);

            HashSet<string> placed = new(StringComparer.Ordinal);

            foreach ((string routeKey, string? group) in CuratedNavigationOrder)
            {
                if (!navigableByRouteKey.ContainsKey(routeKey))
                {
                    continue;
                }

                string groupKey = group ?? string.Empty;
                string href = routeKey == nameof(CropperComponent) ? "api" : $"api/{routeKey}";
                grouped[groupKey].Add(new NavigationEntry(routeKey, group, href));
                placed.Add(routeKey);
            }

            // Auto-classify any newly added public exported type not yet in CuratedNavigationOrder
            foreach (KeyValuePair<string, Type> pair in navigableByRouteKey.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                if (placed.Contains(pair.Key))
                {
                    continue;
                }

                string? inferredGroup = InferNavigationGroup(pair.Value, pair.Key);
                string groupKey = inferredGroup ?? string.Empty;
                string href = pair.Key == nameof(CropperComponent) ? "api" : $"api/{pair.Key}";
                grouped[groupKey].Add(new NavigationEntry(pair.Key, inferredGroup, href));
            }

            List<NavigationEntry> ordered = [];
            foreach (string groupKey in NavigationGroupOrder)
            {
                ordered.AddRange(grouped[groupKey]);
            }

            return ordered;
        }

        private static string? InferNavigationGroup(Type type, string routeKey)
        {
            if (type.IsSubclassOf(typeof(Exception)))
            {
                return "Exceptions";
            }

            if (type.Namespace?.Contains(".Events", StringComparison.Ordinal) == true || routeKey.EndsWith("Event", StringComparison.Ordinal))
            {
                return "Events";
            }

            if (routeKey.EndsWith("Options", StringComparison.Ordinal))
            {
                return "Options";
            }

            if (type.IsAssignableTo(typeof(IComponent)))
            {
                return "Elements";
            }

            if (type.IsInterface)
            {
                return "Services";
            }

            if (type.IsAbstract && type.IsSealed)
            {
                return "Helpers";
            }

            return "Data";
        }

        private static CompiledContract CompileContract(
            Type type,
            IReadOnlyList<Type> exportedTypes,
            FrozenSet<string> publishedContractNames)
        {
            string routeKey = GetRouteKey(type);
            string displayName = TypeNameHelper.GetTypeDisplay(type, false, true);

            bool isHelper = false;
            bool isContract = true;
            bool? isComponentContract = null;
            string kindName;

            if (type.IsInterface || (type.IsAbstract && type.IsSealed))
            {
                isHelper = true;
                isContract = false;
                isComponentContract = false;
                kindName = type.IsInterface ? "Interface" : "Helper";
            }
            else if (type.IsAssignableTo(typeof(IComponent)))
            {
                isContract = false;
                isComponentContract = false;
                kindName = "Component";
            }
            else if (type == typeof(ImageReceiver)
                || type == typeof(CroppedCanvasReceiver)
                || type == typeof(CropperState))
            {
                isContract = false;
                isComponentContract = true;
                kindName = "ComponentContract";
            }
            else
            {
                kindName = type.IsEnum ? "Enum" : "Contract";
            }

            (string? pageLinkHref, string? pageLinkDescription) = !isContract && !isHelper
                ? GetPageLinkInfo(type)
                : (null, null);

            string rawTypeDoc = type.GetDocumentation() ?? string.Empty;
            string processedTypeDoc = ProcessXmlDocumentation(rawTypeDoc, publishedContractNames);
            string descriptionHtml = ExtractXmlSection(processedTypeDoc, "summary");
            string remarksHtml = ExtractXmlSection(processedTypeDoc, "remarks");
            CompiledParameter[] typeParameters = BuildTypeParameters(type, processedTypeDoc);
            string namespaceName = type.Namespace ?? "Cropper.Blazor";
            string declarationSignature = BuildTypeDeclarationSignature(type, displayName);
            CompiledTypeLink[] inheritanceChain = BuildInheritanceChain(type, publishedContractNames);
            CompiledTypeLink[] implementedInterfaces = BuildImplementedInterfaces(type, publishedContractNames);
            CompiledTypeLink[] derivedTypes = BuildDerivedTypes(type, exportedTypes, publishedContractNames);
            CompiledConstructor[] constructors = BuildConstructors(type, displayName, publishedContractNames);

            (CompiledProperty[] properties, CompiledEventCallback[] eventCallbacks) = BuildPropertiesAndEventCallbacks(
                type,
                isContract,
                isHelper,
                isComponentContract,
                publishedContractNames);

            bool showPropertiesDescription = properties.Any(p =>
                !string.IsNullOrWhiteSpace(p.DescriptionHtml) ||
                !string.IsNullOrWhiteSpace(p.RemarksHtml) ||
                p.Exceptions.Length > 0);

            CompiledMethod[] methods = BuildMethods(type, isContract, publishedContractNames);

            return new CompiledContract(
                routeKey,
                displayName,
                kindName,
                isContract,
                isHelper,
                namespaceName,
                declarationSignature,
                pageLinkHref,
                pageLinkDescription,
                descriptionHtml,
                remarksHtml,
                typeParameters,
                inheritanceChain,
                implementedInterfaces,
                derivedTypes,
                constructors,
                properties,
                showPropertiesDescription,
                eventCallbacks,
                methods);
        }

        private static string BuildTypeDeclarationSignature(Type type, string displayName)
        {
            if (type.IsEnum)
            {
                return $"public enum {displayName}";
            }

            if (type.IsInterface)
            {
                Type[] directInterfaces = GetDirectInterfaces(type);
                string suffix = directInterfaces.Length > 0
                    ? $" : {string.Join(", ", directInterfaces.Select(i => TypeNameHelper.GetTypeDisplay(i, false, true)))}"
                    : string.Empty;
                return $"public interface {displayName}{suffix}";
            }

            if (type.IsAbstract && type.IsSealed)
            {
                return $"public static class {displayName}";
            }

            if (type.IsValueType)
            {
                Type[] structInterfaces = GetDirectInterfaces(type);
                string suffix = structInterfaces.Length > 0
                    ? $" : {string.Join(", ", structInterfaces.Select(i => TypeNameHelper.GetTypeDisplay(i, false, true)))}"
                    : string.Empty;
                return $"public struct {displayName}{suffix}";
            }

            string modifier = type.IsAbstract
                ? "abstract "
                : type.IsSealed
                    ? "sealed "
                    : string.Empty;

            List<string> baseParts = [];
            if (type.BaseType is not null && type.BaseType != typeof(object))
            {
                baseParts.Add(TypeNameHelper.GetTypeDisplay(type.BaseType, false, true));
            }

            foreach (Type directInterface in GetDirectInterfaces(type))
            {
                baseParts.Add(TypeNameHelper.GetTypeDisplay(directInterface, false, true));
            }

            string inheritanceSuffix = baseParts.Count > 0
                ? $" : {string.Join(", ", baseParts)}"
                : string.Empty;

            return $"public {modifier}class {displayName}{inheritanceSuffix}";
        }

        private static Type[] GetDirectInterfaces(Type type)
        {
            Type[] allPublicInterfaces = type
                .GetInterfaces()
                .Where(i => i.IsPublic || i.IsNestedPublic)
                .ToArray();

            HashSet<Type> inheritedFromParents = [];
            if (type.BaseType is not null)
            {
                foreach (Type baseIface in type.BaseType.GetInterfaces())
                {
                    inheritedFromParents.Add(baseIface);
                }
            }

            foreach (Type iface in allPublicInterfaces)
            {
                foreach (Type parentIface in iface.GetInterfaces())
                {
                    inheritedFromParents.Add(parentIface);
                }
            }

            return allPublicInterfaces
                .Where(i => !inheritedFromParents.Contains(i))
                .OrderBy(i => i.Name, StringComparer.Ordinal)
                .ToArray();
        }

        private static CompiledTypeLink[] BuildInheritanceChain(Type type, FrozenSet<string> publishedContractNames)
        {
            if (type.IsInterface || type.IsEnum || (type.IsAbstract && type.IsSealed))
            {
                return [];
            }

            List<Type> ancestors = [];
            Type? current = type.BaseType;
            while (current is not null)
            {
                ancestors.Add(current);
                current = current.BaseType;
            }

            if (ancestors.Count == 0)
            {
                return [];
            }

            ancestors.Reverse();
            return ancestors
                .Select(ancestor => BuildTypeLink(ancestor, publishedContractNames))
                .ToArray();
        }

        private static CompiledTypeLink[] BuildImplementedInterfaces(Type type, FrozenSet<string> publishedContractNames)
        {
            if (type.IsEnum || (type.IsAbstract && type.IsSealed))
            {
                return [];
            }

            return type
                .GetInterfaces()
                .Where(i => (i.IsPublic || i.IsNestedPublic) && i != type)
                .OrderBy(i => TypeNameHelper.GetTypeDisplay(i, false, true), StringComparer.Ordinal)
                .Select(i => BuildTypeLink(i, publishedContractNames))
                .ToArray();
        }

        private static CompiledTypeLink[] BuildDerivedTypes(
            Type type,
            IReadOnlyList<Type> exportedTypes,
            FrozenSet<string> publishedContractNames)
        {
            if (type.IsEnum || (type.IsSealed && !type.IsInterface))
            {
                return [];
            }

            List<CompiledTypeLink> derived = [];
            foreach (Type candidate in exportedTypes)
            {
                if (candidate == type)
                {
                    continue;
                }

                bool isDerived = type.IsInterface
                    ? type.IsAssignableFrom(candidate)
                    : candidate.IsSubclassOf(type);

                if (isDerived)
                {
                    derived.Add(BuildTypeLink(candidate, publishedContractNames));
                }
            }

            return derived
                .OrderBy(d => d.DisplayText, StringComparer.Ordinal)
                .ToArray();
        }

        private static CompiledTypeLink BuildTypeLink(Type targetType, FrozenSet<string> publishedContractNames)
        {
            string displayText = TypeNameHelper.GetTypeDisplay(targetType, false, true);
            string routeKey = GetRouteKey(targetType);

            if (publishedContractNames.Contains(routeKey))
            {
                string href = routeKey == nameof(CropperComponent) ? "api" : $"api/{routeKey}";
                return new CompiledTypeLink(displayText, href, IsExternal: false);
            }

            if (DocMethodInfoExtensions.TryGetExternalTypeLink(routeKey, out string? externalHref) && externalHref is not null)
            {
                return new CompiledTypeLink(displayText, externalHref, IsExternal: true);
            }

            return new CompiledTypeLink(displayText, null, IsExternal: false);
        }

        private static CompiledParameter[] BuildTypeParameters(Type type, string processedTypeDoc)
        {
            if (!type.IsGenericTypeDefinition)
            {
                return [];
            }

            return type.GetGenericArguments()
                .Select(arg =>
                {
                    string descHtml = ExtractXmlSection(processedTypeDoc, "typeparam", arg.Name);
                    return new CompiledParameter($"<code>{WebUtility.HtmlEncode(arg.Name)}</code>", arg.Name, descHtml);
                })
                .ToArray();
        }

        private static CompiledConstructor[] BuildConstructors(
            Type type,
            string displayName,
            FrozenSet<string> publishedContractNames)
        {
            if (type.IsEnum ||
                type.IsInterface ||
                (type.IsAbstract && type.IsSealed) ||
                type.IsAssignableTo(typeof(IComponent)))
            {
                return [];
            }

            ConstructorInfo[] candidateConstructors = type
                .GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(c => c.IsPublic || (type.IsAbstract && !type.IsSealed && c.IsFamily))
                .OrderBy(c => c.GetParameters().Length)
                .ThenBy(c => c.GetSignature(), StringComparer.Ordinal)
                .ToArray();

            List<CompiledConstructor> constructors = new(candidateConstructors.Length);
            foreach (ConstructorInfo ctor in candidateConstructors)
            {
                ObsoleteAttribute? obsoleteAttr = ctor.GetCustomAttribute<ObsoleteAttribute>(true);
                string rawDoc = ctor.GetDocumentation() ?? string.Empty;
                string processedDoc = ProcessXmlDocumentation(rawDoc, publishedContractNames);

                CompiledParameter[] parameters = ctor.GetParameters()
                    .Select(p =>
                    {
                        string paramTypeHtml = TypeNameHelper.GetTypeDisplay(
                            p.ParameterType,
                            false,
                            true,
                            name => FormatKnownLinkOrCode(name, publishedContractNames));
                        string paramName = p.Name ?? string.Empty;
                        string paramDescHtml = ExtractXmlSection(processedDoc, "param", paramName);
                        return new CompiledParameter(paramTypeHtml, paramName, paramDescHtml);
                    })
                    .ToArray();

                string summaryHtml = ExtractXmlSection(processedDoc, "summary");
                if (string.IsNullOrWhiteSpace(summaryHtml))
                {
                    summaryHtml = $"Initializes a new instance of the <code>{WebUtility.HtmlEncode(displayName)}</code> class.";
                }

                string remarksHtml = ExtractXmlSection(processedDoc, "remarks");
                CompiledException[] exceptions = ExtractXmlExceptions(processedDoc, publishedContractNames);

                constructors.Add(new CompiledConstructor(
                    ctor.GetSignature(),
                    obsoleteAttr?.Message ?? string.Empty,
                    parameters,
                    summaryHtml,
                    remarksHtml,
                    exceptions));
            }

            return constructors.ToArray();
        }

        private static (string? Href, string? Description) GetPageLinkInfo(Type type)
        {
            if (type == typeof(CropperComponent))
            {
                return ("examples/cropperusage", string.Empty);
            }

            if (type == typeof(CropperViewer) || type == typeof(CropperState))
            {
                return ("examples/preview", "See live CropperViewer preview examples.");
            }

            if (type == typeof(CroppedCanvasReceiver))
            {
                return ("examples/cropping#pull-based-canvas-receiver", "See 'Pull-Based Canvas Receiver' and 'Crop a polygon image' examples.");
            }

            if (type == typeof(ImageReceiver))
            {
                return ("examples/cropping#zero-copy-object-url-export", "See 'Zero-Copy Object URL Export', 'Replace image', or 'Rebuild cropper' non-blocking ImageReceiver examples.");
            }

            if (type.IsAssignableTo(typeof(IComponent)))
            {
                return ("examples/elements", "Explore Cropper.js v2 custom elements and typed element options.");
            }

            return (null, null);
        }

        private static (CompiledProperty[] Properties, CompiledEventCallback[] EventCallbacks) BuildPropertiesAndEventCallbacks(
            Type type,
            bool isContract,
            bool isHelper,
            bool? isComponentContract,
            FrozenSet<string> publishedContractNames)
        {
            List<CompiledProperty> properties = [];
            List<CompiledEventCallback> eventCallbacks = [];

            if (type.IsEnum)
            {
                CompiledTypeDisplay enumSelfDisplay = BuildTypeDisplay(type, type, publishedContractNames);
                foreach (object enumValue in Enum.GetValues(type))
                {
                    string enumItemName = enumValue.ToString() ?? string.Empty;
                    string rawDoc = ((Enum)enumValue).GetDocumentation() ?? string.Empty;
                    string processedDoc = ProcessXmlDocumentation(rawDoc, publishedContractNames);
                    string summaryHtml = ExtractXmlSection(processedDoc, "summary");
                    string remarksHtml = ExtractXmlSection(processedDoc, "remarks");
                    string numericValue = Convert.ToInt32(enumValue).ToString();
                    string? serializedEnumValue = type
                        .GetField(enumItemName, BindingFlags.Public | BindingFlags.Static)?
                        .GetCustomAttribute<EnumMemberAttribute>()?
                        .Value;
                    string formattedEnumValue = !string.IsNullOrWhiteSpace(serializedEnumValue)
                        ? $"{numericValue} (\"{serializedEnumValue}\")"
                        : numericValue;

                    properties.Add(new CompiledProperty(
                        enumItemName,
                        enumSelfDisplay,
                        formattedEnumValue,
                        summaryHtml,
                        IsTwoWay: false,
                        remarksHtml,
                        [],
                        JsonPropertyName: null));
                }

                return (properties.ToArray(), []);
            }

            IEnumerable<PropertyInfo> propertyInfos = GetCandidateProperties(type, isContract, isHelper, isComponentContract);

            bool isOpenJsEventData = type == typeof(JSEventData<>);
            object? sampleInstance = null;
            bool sampleInstanceInitialized = false;
            HashSet<string>? twoWayPropertyNames = null;

            try
            {
                foreach (PropertyInfo info in propertyInfos.OrderBy(x => x.Name, StringComparer.Ordinal))
                {
                    string rawDoc = info.GetDocumentation() ?? string.Empty;
                    string processedDoc = ProcessXmlDocumentation(rawDoc, publishedContractNames);
                    string summaryHtml = ExtractXmlSection(processedDoc, "summary");
                    string remarksHtml = ExtractXmlSection(processedDoc, "remarks");
                    CompiledException[] exceptions = ExtractXmlExceptions(processedDoc, publishedContractNames);

                    if (IsEventCallback(info))
                    {
                        if (!isContract && (isComponentContract == true || info.IsDefined(typeof(ParameterAttribute), true)))
                        {
                            string formattedTypeHtml = FormatTypeWithLinks(info.PropertyType, publishedContractNames);
                            eventCallbacks.Add(new CompiledEventCallback(
                                info.Name,
                                formattedTypeHtml,
                                summaryHtml,
                                IsTwoWay: info.Name.EndsWith("Changed", StringComparison.Ordinal)));
                        }

                        if (info.Name.EndsWith("Changed", StringComparison.Ordinal) &&
                            info.PropertyType.Name.Contains("EventCallback", StringComparison.Ordinal) &&
                            info.IsDefined(typeof(ParameterAttribute), true) &&
                            !info.IsDefined(typeof(ObsoleteAttribute), true))
                        {
                            twoWayPropertyNames ??= new HashSet<string>(StringComparer.Ordinal);
                            twoWayPropertyNames.Add(info.Name[..^"Changed".Length]);
                        }
                    }
                    else
                    {
                        if (!sampleInstanceInitialized)
                        {
                            sampleInstance = CreateDefaultSampleInstance(type, isOpenJsEventData);
                            sampleInstanceInitialized = true;
                        }

                        object? rawDefault = GetPropertyDefaultValue(info, sampleInstance, isOpenJsEventData);
                        string defaultValue = rawDefault.PresentDefaultValue(info);
                        CompiledTypeDisplay typeDisplay = BuildTypeDisplay(type, info.PropertyType, publishedContractNames);
                        string? jsonPropertyName = info.GetCustomAttribute<JsonPropertyNameAttribute>(true)?.Name;

                        properties.Add(new CompiledProperty(
                            info.Name,
                            typeDisplay,
                            defaultValue,
                            summaryHtml,
                            IsTwoWay: false,
                            remarksHtml,
                            exceptions,
                            jsonPropertyName));
                    }
                }
            }
            finally
            {
                if (sampleInstance is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }

            if (twoWayPropertyNames is not null)
            {
                for (int i = 0; i < properties.Count; i++)
                {
                    if (twoWayPropertyNames.Contains(properties[i].Name))
                    {
                        properties[i] = properties[i] with { IsTwoWay = true };
                    }
                }
            }

            return (properties.ToArray(), eventCallbacks.ToArray());
        }

        private static object? GetPropertyDefaultValue(PropertyInfo info, object? sampleInstance, bool isOpenJsEventData)
        {
            if (info.GetMethod?.IsStatic == true)
            {
                return info.GetValue(null);
            }

            if (sampleInstance is null)
            {
                return null;
            }

            if (isOpenJsEventData)
            {
                PropertyInfo? closedProp = typeof(JSEventData<object>).GetProperty(info.Name);
                return closedProp?.GetValue(sampleInstance);
            }

            return info.GetValue(sampleInstance);
        }

        private static object? CreateDefaultSampleInstance(Type type, bool isOpenJsEventData)
        {
            if (type.IsInterface || type.IsAbstract)
            {
                return null;
            }

            if (isOpenJsEventData)
            {
                return new JSEventData<object>();
            }

            if (type.IsAssignableTo(typeof(IComponent)))
            {
                return Activator.CreateInstance(type);
            }

            ConstructorInfo[] constructors = type.GetConstructors();
            if (constructors.Length == 0 || constructors.Any(c => c.GetParameters().Length == 0))
            {
                return Activator.CreateInstance(type);
            }

            if (type == typeof(CroppedCanvas))
            {
                return new CroppedCanvas(default!);
            }

            if (type == typeof(CroppedCanvasReceiver))
            {
                return new CroppedCanvasReceiver(default!, default!);
            }

            if (type == typeof(ImageProcessingException))
            {
                return new ImageProcessingException(default!);
            }

            return null;
        }

        private static IEnumerable<PropertyInfo> GetCandidateProperties(
            Type type,
            bool isContract,
            bool isHelper,
            bool? isComponentContract)
        {
            if (type.IsInterface)
            {
                return CollectInterfaceProperties(type);
            }

            if (isContract || isHelper || isComponentContract == true)
            {
                IEnumerable<PropertyInfo> contractProperties = type.GetPropertyInfos();
                return type.IsSubclassOf(typeof(Exception))
                    ? contractProperties.Where(p => p.DeclaringType != typeof(Exception))
                    : contractProperties;
            }

            Assembly cropperAssembly = typeof(CropperComponent).Assembly;
            return type
                .GetPropertyInfos()
                .Where(p => p.IsDefined(typeof(ParameterAttribute), true) || p.DeclaringType?.Assembly == cropperAssembly);
        }

        private static List<PropertyInfo> CollectInterfaceProperties(Type interfaceType)
        {
            List<PropertyInfo> results = [];
            HashSet<string> seen = new(StringComparer.Ordinal);

            foreach (Type current in GetInterfaceHierarchy(interfaceType))
            {
                foreach (PropertyInfo property in current.GetProperties(DeclaredPublicMembersFlags))
                {
                    string identityKey = BuildPropertyIdentityKey(property);
                    if (seen.Add(identityKey))
                    {
                        results.Add(property);
                    }
                }
            }

            return results;
        }

        private static List<MethodInfo> CollectInterfaceMethods(Type interfaceType)
        {
            List<MethodInfo> results = [];
            HashSet<string> seen = new(StringComparer.Ordinal);

            foreach (Type current in GetInterfaceHierarchy(interfaceType))
            {
                foreach (MethodInfo method in current.GetMethods(DeclaredPublicMembersFlags))
                {
                    string identityKey = BuildMethodIdentityKey(method);
                    if (seen.Add(identityKey))
                    {
                        results.Add(method);
                    }
                }
            }

            return results;
        }

        private static IEnumerable<Type> GetInterfaceHierarchy(Type interfaceType)
        {
            yield return interfaceType;

            foreach (Type inherited in interfaceType.GetInterfaces())
            {
                yield return inherited;
            }
        }

        private static string BuildPropertyIdentityKey(PropertyInfo property)
        {
            ParameterInfo[] indexParams = property.GetIndexParameters();
            if (indexParams.Length == 0)
            {
                return property.Name;
            }

            return $"{property.Name}[{string.Join(",", indexParams.Select(p => p.ParameterType.FullName ?? p.ParameterType.Name))}]";
        }

        private static string BuildMethodIdentityKey(MethodInfo method)
        {
            ParameterInfo[] parameters = method.GetParameters();
            string paramTypes = string.Join(",", parameters.Select(p => p.ParameterType.FullName ?? p.ParameterType.Name));
            return $"{method.Name}`{method.GetGenericArguments().Length}({paramTypes})";
        }

        private static CompiledMethod[] BuildMethods(Type type, bool isContract, FrozenSet<string> publishedContractNames)
        {
            if (type.IsEnum)
            {
                return [];
            }

            IEnumerable<MethodInfo> candidateMethods = type.IsInterface
                ? CollectInterfaceMethods(type)
                : type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.FlattenHierarchy | BindingFlags.Static);

            List<CompiledMethod> methods = [];

            foreach (MethodInfo info in candidateMethods.OrderBy(x => x.Name, StringComparer.Ordinal))
            {
                if (HiddenMethods.Contains(info.Name) ||
                    info.Name.StartsWith("get_", StringComparison.Ordinal) ||
                    info.Name.StartsWith("set_", StringComparison.Ordinal) ||
                    info.Name.StartsWith("add_", StringComparison.Ordinal) ||
                    info.Name.StartsWith("remove_", StringComparison.Ordinal))
                {
                    continue;
                }

                if (info.GetBaseDefinition().DeclaringType == typeof(Enum))
                {
                    continue;
                }

                if (isContract &&
                    (info.IsSpecialName ||
                     info.DeclaringType == typeof(object) ||
                     info.DeclaringType == typeof(ValueType) ||
                     info.DeclaringType == typeof(Exception)))
                {
                    continue;
                }

                bool isJsInvokable = info.IsDefined(typeof(JSInvokableAttribute), true);
                ObsoleteAttribute? obsoleteAttr = info.GetCustomAttribute<ObsoleteAttribute>(true);

                string rawDoc = info.GetDocumentation() ?? string.Empty;
                string formattedReturnSignature = FormatTypeWithLinks(info.ReturnType, publishedContractNames);
                string processedDoc = ProcessXmlDocumentation(rawDoc, publishedContractNames, formattedReturnSignature);

                CompiledParameter[] parameters = info.GetParameters()
                    .Select(p =>
                    {
                        string paramTypeHtml = TypeNameHelper.GetTypeDisplay(
                            p.ParameterType,
                            false,
                            true,
                            name => FormatKnownLinkOrCode(name, publishedContractNames));
                        string paramName = p.Name ?? string.Empty;
                        string paramDescHtml = ExtractXmlSection(processedDoc, "param", paramName);
                        return new CompiledParameter(paramTypeHtml, paramName, paramDescHtml);
                    })
                    .ToArray();

                string returnDocHtml = ExtractXmlSection(processedDoc, "returns");
                string returnHtml = !string.IsNullOrEmpty(returnDocHtml)
                    ? returnDocHtml
                    : WebUtility.HtmlEncode(TypeNameHelper.GetTypeDisplay(info.ReturnParameter.ParameterType, false, true));

                string summaryHtml = ExtractXmlSection(processedDoc, "summary");
                string remarksHtml = ExtractXmlSection(processedDoc, "remarks");
                CompiledException[] exceptions = ExtractXmlExceptions(processedDoc, publishedContractNames);

                methods.Add(new CompiledMethod(
                    info.GetSignature(),
                    obsoleteAttr?.Message ?? string.Empty,
                    isJsInvokable,
                    parameters,
                    returnHtml,
                    summaryHtml,
                    remarksHtml,
                    exceptions));
            }

            return methods.ToArray();
        }

        private static bool IsEventCallback(PropertyInfo propertyInfo)
        {
            string fullName = propertyInfo.PropertyType.FullName ?? string.Empty;
            string name = propertyInfo.PropertyType.Name;

            return (name.Contains("EventCallback", StringComparison.Ordinal) && fullName.Contains(typeof(EventCallback).Namespace ?? string.Empty, StringComparison.Ordinal))
                || (name.Contains("Action", StringComparison.Ordinal) && fullName.Contains(typeof(Action).Namespace ?? string.Empty, StringComparison.Ordinal))
                || (name.Contains("Func", StringComparison.Ordinal) && fullName.Contains(typeof(Func<>).Namespace ?? string.Empty, StringComparison.Ordinal));
        }

        private static CompiledTypeDisplay BuildTypeDisplay(Type ownerType, Type propertyType, FrozenSet<string> publishedContractNames)
        {
            Type nonNullableType = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
            string displayText = TypeNameHelper.GetTypeDisplay(propertyType, false, true);

            if (nonNullableType.IsEnum)
            {
                bool isSelfEnum = nonNullableType == ownerType;
                string[] tooltipLines = isSelfEnum
                    ? []
                    : Enum.GetNames(nonNullableType).Select(name => $"{nonNullableType.Name}.{name}").ToArray();

                string routeKey = GetRouteKey(nonNullableType);
                string htmlLink = !isSelfEnum && publishedContractNames.Contains(routeKey)
                    ? DocMethodInfoExtensions.FormatTypeLink($"api/{routeKey}", displayText)
                    : string.Empty;

                return new CompiledTypeDisplay(
                    displayText,
                    htmlLink,
                    IsEnum: true,
                    ShowEnumTooltip: !isSelfEnum,
                    tooltipLines);
            }

            string nonEnumHtmlLink = BuildNonEnumTypeLink(propertyType, nonNullableType, displayText, publishedContractNames);

            return new CompiledTypeDisplay(
                displayText,
                nonEnumHtmlLink,
                IsEnum: false,
                ShowEnumTooltip: false,
                []);
        }

        private static string BuildNonEnumTypeLink(
            Type propertyType,
            Type nonNullableType,
            string displayText,
            FrozenSet<string> publishedContractNames)
        {
            if (!nonNullableType.IsGenericType)
            {
                string routeKey = GetRouteKey(nonNullableType);
                if (publishedContractNames.Contains(routeKey))
                {
                    return DocMethodInfoExtensions.FormatTypeLink($"api/{routeKey}", displayText);
                }

                if (DocMethodInfoExtensions.TryGetExternalTypeLink(nonNullableType.Name, out string? externalHref) && externalHref is not null)
                {
                    return DocMethodInfoExtensions.FormatTypeLink(externalHref, displayText);
                }

                return string.Empty;
            }

            if (HasAnyLinkedType(nonNullableType, publishedContractNames))
            {
                return TypeNameHelper.GetTypeDisplay(
                    propertyType,
                    false,
                    true,
                    name => FormatKnownLinkOrPlain(name, publishedContractNames));
            }

            return string.Empty;
        }

        private static bool HasAnyLinkedType(Type type, FrozenSet<string> publishedContractNames)
        {
            Type nonNullable = Nullable.GetUnderlyingType(type) ?? type;
            string routeKey = GetRouteKey(nonNullable);

            if (publishedContractNames.Contains(routeKey) || DocMethodInfoExtensions.TryGetExternalTypeLink(routeKey, out _))
            {
                return true;
            }

            if (nonNullable.IsGenericType)
            {
                foreach (Type arg in nonNullable.GetGenericArguments())
                {
                    if (HasAnyLinkedType(arg, publishedContractNames))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static string FormatTypeWithLinks(Type type, FrozenSet<string> publishedContractNames)
        {
            return TypeNameHelper.GetTypeDisplay(
                type,
                false,
                true,
                name => FormatKnownLinkOrCode(name, publishedContractNames));
        }

        private static string FormatKnownLinkOrCode(string name, FrozenSet<string> publishedContractNames)
        {
            if (name is "string" or "bool" or "int" or "long" or "float" or "double" or "decimal" or "void" or "object" or "byte[]")
            {
                return $"<code>{name}</code>";
            }

            return FormatKnownLinkOrPlain(name, publishedContractNames);
        }

        private static string FormatKnownLinkOrPlain(string name, FrozenSet<string> publishedContractNames)
        {
            string trimmed = name.Trim();
            bool isNullable = trimmed.EndsWith('?');
            string lookupName = isNullable ? trimmed[..^1] : trimmed;

            if (DocMethodInfoExtensions.TryGetExternalTypeLink(lookupName, out string? externalHref) && externalHref is not null)
            {
                return DocMethodInfoExtensions.FormatTypeLink(externalHref, trimmed);
            }

            if (publishedContractNames.Contains(lookupName))
            {
                return DocMethodInfoExtensions.FormatTypeLink($"api/{lookupName}", trimmed);
            }

            return WebUtility.HtmlEncode(trimmed);
        }

        private static string ProcessXmlDocumentation(
            string rawDoc,
            FrozenSet<string> publishedContractNames,
            string? formattedReturnSignature = null)
        {
            if (string.IsNullOrWhiteSpace(rawDoc))
            {
                return string.Empty;
            }

            string doc = rawDoc;
            if (formattedReturnSignature is not null)
            {
                doc = ConvertSeeTagsForMethod(doc, formattedReturnSignature);
            }

            doc = WhitespaceRegex().Replace(doc, " ");
            doc = ConvertCrefToHtml(doc, publishedContractNames);
            doc = ConvertMarkdownLinksToHtml(doc);
            doc = ConvertXmlCodeTagsToHtml(doc);
            doc = ConvertXmlParagraphTagsToHtml(doc);
            doc = ConvertInlineBackticksToCode(doc);

            return doc.Trim();
        }

        private static CompiledException[] ExtractXmlExceptions(string documentation, FrozenSet<string> publishedContractNames)
        {
            if (string.IsNullOrEmpty(documentation) || !documentation.Contains("<exception", StringComparison.Ordinal))
            {
                return [];
            }

            List<CompiledException> exceptions = [];
            foreach (Match match in ExceptionElementRegex().Matches(documentation))
            {
                string rawCref = match.Groups[1].Value.Trim();
                string descriptionHtml = match.Groups[2].Value.Trim();

                string cleanCref = rawCref.StartsWith("T:", StringComparison.Ordinal)
                    ? rawCref[2..]
                    : rawCref;
                string typeName = cleanCref.RemoveNamespace().Split('`')[0];

                string? href = null;
                if (publishedContractNames.Contains(typeName))
                {
                    href = $"api/{typeName}";
                }
                else if (DocMethodInfoExtensions.TryGetExternalTypeLink(typeName, out string? externalHref))
                {
                    href = externalHref;
                }

                exceptions.Add(new CompiledException(typeName, href, descriptionHtml));
            }

            return exceptions.ToArray();
        }

        private static string ConvertXmlParagraphTagsToHtml(string text)
        {
            return text
                .Replace("<para>", "<p>", StringComparison.Ordinal)
                .Replace("</para>", "</p>", StringComparison.Ordinal);
        }

        private static string ExtractXmlSection(string documentation, string tagName, string parameterName = "")
        {
            if (string.IsNullOrEmpty(documentation))
            {
                return string.Empty;
            }

            string startTag = string.IsNullOrEmpty(parameterName)
                ? $"<{tagName}>"
                : $"<{tagName} name=\"{parameterName}\">";

            int startIndex = documentation.IndexOf(startTag, StringComparison.Ordinal);
            if (startIndex < 0)
            {
                return string.Empty;
            }

            int contentStart = startIndex + startTag.Length;
            string endTag = $"</{tagName}>";
            int endIndex = documentation.IndexOf(endTag, contentStart, StringComparison.Ordinal);
            if (endIndex < 0)
            {
                return string.Empty;
            }

            return documentation.AsSpan(contentStart, endIndex - contentStart)
                .Trim()
                .ToString();
        }

        private static string ConvertMarkdownLinksToHtml(string text)
        {
            return HrefTagRegex().Replace(text, match =>
            {
                string href = match.Groups[2].Value.Trim();
                string linkText = WebUtility.HtmlEncode(match.Groups[3].Value);

                if (!href.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                    !href.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                    !href.StartsWith("api/", StringComparison.OrdinalIgnoreCase))
                {
                    return linkText;
                }

                string encodedHref = WebUtility.HtmlEncode(href);
                return $"<a target=\"_blank\" rel=\"noopener noreferrer\" style=\"color: var(--mud-palette-primary);\" href=\"{encodedHref}\">{linkText}</a>";
            });
        }

        private static string ConvertXmlCodeTagsToHtml(string text)
        {
            return XmlCodeTagRegex().Replace(text, "<code>$1</code>");
        }

        private static string ConvertInlineBackticksToCode(string text)
        {
            return InlineBacktickRegex().Replace(text, "<code>$1</code>");
        }

        private static string ConvertCrefToHtml(string text, FrozenSet<string> publishedContractNames)
        {
            string processed = ParamRefRegex().Replace(text, "<code>$1</code>");
            processed = LangwordSeeRegex().Replace(processed, "<code>$1</code>");

            return CrefTagRegex().Replace(processed, match =>
            {
                string cref = match.Groups[2].Value;
                string shortName = cref.RemoveNamespace();

                if (cref.StartsWith("M:", StringComparison.Ordinal) ||
                    cref.StartsWith("P:", StringComparison.Ordinal) ||
                    cref.StartsWith("F:", StringComparison.Ordinal))
                {
                    if (cref.Contains("Cropper.Blazor.Models.CropperComponentType.", StringComparison.Ordinal))
                    {
                        (string enumName, string enumItemName) = cref.RemoveNamespaceFromEnumValue();
                        return DocMethodInfoExtensions.FormatTypeLink($"api/{enumName}", $"{enumName}.{enumItemName}");
                    }

                    string member = cref[2..];
                    int parenIndex = member.IndexOf('(');
                    if (parenIndex >= 0)
                    {
                        member = member[..parenIndex];
                    }

                    return $"<code>{member.RemoveNamespace()}</code>";
                }

                if (cref.EndsWith("Microsoft.AspNetCore.Components.Web.ErrorEventArgs", StringComparison.Ordinal))
                {
                    return DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.web.erroreventargs", shortName);
                }

                if (cref.EndsWith("System.Threading.Tasks.Task", StringComparison.Ordinal))
                {
                    return DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task", shortName);
                }

                if (cref.EndsWith("System.IO.Stream", StringComparison.Ordinal))
                {
                    return DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/system.io.stream", shortName);
                }

                if (cref.EndsWith("System.IO.MemoryStream", StringComparison.Ordinal))
                {
                    return DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/system.io.memorystream", shortName);
                }

                if (cref.EndsWith("System.IDisposable", StringComparison.Ordinal))
                {
                    return DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/system.idisposable", shortName);
                }

                if (cref.EndsWith("Microsoft.JSInterop.JSDisconnectedException", StringComparison.Ordinal))
                {
                    return DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.jsdisconnectedexception", shortName);
                }

                if (cref.EndsWith("Microsoft.AspNetCore.Components.Web.EventHandlers", StringComparison.Ordinal))
                {
                    return DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.web.eventhandlers", shortName);
                }

                if (cref.EndsWith("Microsoft.AspNetCore.Components.EventHandlerAttribute", StringComparison.Ordinal))
                {
                    return DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.eventhandlerattribute", shortName);
                }

                if (cref.StartsWith("T:System.", StringComparison.Ordinal) || cref.StartsWith("T:Microsoft.", StringComparison.Ordinal))
                {
                    string cleanName = shortName.Split('`')[0];
                    if (DocMethodInfoExtensions.TryGetExternalTypeLink(cleanName, out string? externalHref) && externalHref is not null)
                    {
                        return DocMethodInfoExtensions.FormatTypeLink(externalHref, cleanName);
                    }

                    return $"<code>{cleanName}</code>";
                }

                string cleanRouteKey = shortName.Split('`')[0];
                if (publishedContractNames.Contains(cleanRouteKey))
                {
                    return DocMethodInfoExtensions.FormatTypeLink($"api/{cleanRouteKey}", cleanRouteKey);
                }

                return $"<code>{cleanRouteKey}</code>";
            });
        }

        private static string ConvertSeeTagsForMethod(string doc, string formattedReturnSignature)
        {
            return doc
                .Replace("<br />", string.Empty, StringComparison.Ordinal)
                .Replace("<see cref=\"T:Microsoft.JSInterop.IJSObjectReference\" />", DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.ijsobjectreference", "IJSObjectReference"), StringComparison.Ordinal)
                .Replace("<see cref=\"T:Microsoft.AspNetCore.Components.ElementReference\" />", DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.elementreference", "ElementReference"), StringComparison.Ordinal)
                .Replace("<see cref=\"T:Microsoft.AspNetCore.Components.Forms.IBrowserFile\" />", DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.forms.ibrowserfile", "IBrowserFile"), StringComparison.Ordinal)
                .Replace("<see cref=\"T:Microsoft.JSInterop.DotNetObjectReference\" />", DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.dotnetobjectreference", "DotNetObjectReference"), StringComparison.Ordinal)
                .Replace("<see cref=\"T:Microsoft.JSInterop.DotNetStreamReference\" />", DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/microsoft.jsinterop.dotnetstreamreference", "DotNetStreamReference"), StringComparison.Ordinal)
                .Replace("<see cref=\"T:System.Threading.Tasks.ValueTask\" />", DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.valuetask", "ValueTask"), StringComparison.Ordinal)
                .Replace("<see cref=\"T:System.Threading.Tasks.ValueTask`1\" />", formattedReturnSignature, StringComparison.Ordinal)
                .Replace("<see cref=\"T:System.Threading.Tasks.Task\" />", DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task", "Task"), StringComparison.Ordinal)
                .Replace("<see cref=\"T:System.Threading.Tasks.Task`1\" />", formattedReturnSignature, StringComparison.Ordinal)
                .Replace("<see cref=\"T:System.Nullable`1\" />", formattedReturnSignature, StringComparison.Ordinal)
                .Replace("<see cref=\"T:Cropper.Blazor.Events.JSEventData`1\" />", DocMethodInfoExtensions.FormatTypeLink("api/JSEventData", "JSEventData"), StringComparison.Ordinal)
                .Replace("<see cref=\"T:System.Threading.CancellationToken\" />", DocMethodInfoExtensions.FormatTypeLink("https://learn.microsoft.com/en-us/dotnet/api/system.threading.cancellationtoken", "CancellationToken"), StringComparison.Ordinal);
        }

        private static string GenerateApiDocsCode(List<CompiledContract> contracts, List<NavigationEntry> navigationEntries)
        {
            StringBuilder sb = new(128 * 1024);
            AppendHeader(sb);
            sb.Append("#nullable enable\r\n\r\n");
            sb.Append("using System.Collections.Generic;\r\n\r\n");
            sb.Append("namespace Cropper.Blazor.Client.Models;\r\n\r\n");
            sb.Append("public static class ApiDocsCatalog\r\n");
            sb.Append("{\r\n");

            // NavigationLinks
            sb.Append("    public static readonly IReadOnlyList<DocsLink> NavigationLinks =\r\n");
            sb.Append("    [\r\n");
            foreach (NavigationEntry entry in navigationEntries)
            {
                if (entry.Group is null)
                {
                    sb.Append($"        new() {{ Title = {Quote(entry.RouteKey)}, Href = {Quote(entry.Href)} }},\r\n");
                }
                else
                {
                    sb.Append($"        new() {{ Group = {Quote(entry.Group)}, Title = {Quote(entry.RouteKey)}, Href = {Quote(entry.Href)} }},\r\n");
                }
            }
            sb.Append("    ];\r\n\r\n");

            // GetContract switch
            sb.Append("    public static ApiContractDoc? GetContract(string? name)\r\n");
            sb.Append("    {\r\n");
            sb.Append("        if (string.IsNullOrWhiteSpace(name))\r\n");
            sb.Append("        {\r\n");
            sb.Append("            return CreateCropperComponent();\r\n");
            sb.Append("        }\r\n\r\n");
            sb.Append("        int anchorIndex = name.IndexOf('#');\r\n");
            sb.Append("        if (anchorIndex >= 0)\r\n");
            sb.Append("        {\r\n");
            sb.Append("            name = name[..anchorIndex];\r\n");
            sb.Append("        }\r\n\r\n");
            sb.Append("        if (string.IsNullOrWhiteSpace(name))\r\n");
            sb.Append("        {\r\n");
            sb.Append("            return null;\r\n");
            sb.Append("        }\r\n\r\n");
            sb.Append("        return name.ToLowerInvariant() switch\r\n");
            sb.Append("        {\r\n");
            foreach (CompiledContract contract in contracts)
            {
                sb.Append($"            {Quote(contract.RouteKey.ToLowerInvariant())} => Create{contract.RouteKey}(),\r\n");
            }
            sb.Append("            _ => null\r\n");
            sb.Append("        };\r\n");
            sb.Append("    }\r\n");

            // Individual factory methods so only visited contracts allocate
            foreach (CompiledContract contract in contracts)
            {
                sb.Append("\r\n");
                sb.Append($"    private static ApiContractDoc Create{contract.RouteKey}() => new(\r\n");
                sb.Append($"        RouteKey: {Quote(contract.RouteKey)},\r\n");
                sb.Append($"        DisplayName: {Quote(contract.DisplayName)},\r\n");
                sb.Append($"        Kind: ApiContractKind.{contract.KindName},\r\n");
                sb.Append($"        IsContract: {BoolLiteral(contract.IsContract)},\r\n");
                sb.Append($"        IsHelper: {BoolLiteral(contract.IsHelper)},\r\n");
                sb.Append($"        Namespace: {Quote(contract.Namespace)},\r\n");
                sb.Append($"        DeclarationSignature: {Quote(contract.DeclarationSignature)},\r\n");
                sb.Append($"        PageLinkHref: {NullableQuote(contract.PageLinkHref)},\r\n");
                sb.Append($"        PageLinkDescription: {NullableQuote(contract.PageLinkDescription)},\r\n");
                sb.Append($"        DescriptionHtml: {Quote(contract.DescriptionHtml)},\r\n");
                sb.Append($"        RemarksHtml: {Quote(contract.RemarksHtml)},\r\n");
                sb.Append($"        TypeParameters: {FormatParametersArray(contract.TypeParameters)},\r\n");
                sb.Append($"        InheritanceChain: {FormatTypeLinksArray(contract.InheritanceChain)},\r\n");
                sb.Append($"        ImplementedInterfaces: {FormatTypeLinksArray(contract.ImplementedInterfaces)},\r\n");
                sb.Append($"        DerivedTypes: {FormatTypeLinksArray(contract.DerivedTypes)},\r\n");

                // Constructors
                if (contract.Constructors.Length == 0)
                {
                    sb.Append("        Constructors: [],\r\n");
                }
                else
                {
                    sb.Append("        Constructors:\r\n");
                    sb.Append("        [\r\n");
                    foreach (CompiledConstructor ctor in contract.Constructors)
                    {
                        string parametersExpr = FormatParametersArray(ctor.Parameters);
                        string trailingDetails = FormatTrailingMemberDetails(ctor.RemarksHtml, ctor.Exceptions);
                        sb.Append($"            new({Quote(ctor.Signature)}, {Quote(ctor.WarningSignatureMessage)}, {parametersExpr}, {Quote(ctor.DescriptionHtml)}{trailingDetails}),\r\n");
                    }
                    sb.Append("        ],\r\n");
                }

                // Properties
                if (contract.Properties.Length == 0)
                {
                    sb.Append("        Properties: [],\r\n");
                }
                else
                {
                    sb.Append("        Properties:\r\n");
                    sb.Append("        [\r\n");
                    foreach (CompiledProperty prop in contract.Properties)
                    {
                        string tooltipLines = prop.Type.EnumTooltipLines.Length == 0
                            ? "[]"
                            : $"[{string.Join(", ", prop.Type.EnumTooltipLines.Select(Quote))}]";
                        string trailingDetails = FormatPropertyTrailingDetails(prop.RemarksHtml, prop.Exceptions, prop.JsonPropertyName);
                        sb.Append($"            new({Quote(prop.Name)}, new({Quote(prop.Type.DisplayText)}, {Quote(prop.Type.HtmlLink)}, {BoolLiteral(prop.Type.IsEnum)}, {BoolLiteral(prop.Type.ShowEnumTooltip)}, {tooltipLines}), {Quote(prop.DefaultValue)}, {Quote(prop.DescriptionHtml)}, {BoolLiteral(prop.IsTwoWay)}{trailingDetails}),\r\n");
                    }
                    sb.Append("        ],\r\n");
                }

                sb.Append($"        ShowPropertiesDescription: {BoolLiteral(contract.ShowPropertiesDescription)},\r\n");

                // EventCallbacks
                if (contract.EventCallbacks.Length == 0)
                {
                    sb.Append("        EventCallbacks: [],\r\n");
                }
                else
                {
                    sb.Append("        EventCallbacks:\r\n");
                    sb.Append("        [\r\n");
                    foreach (CompiledEventCallback ev in contract.EventCallbacks)
                    {
                        sb.Append($"            new({Quote(ev.Name)}, {Quote(ev.FormattedTypeHtml)}, {Quote(ev.DescriptionHtml)}, {BoolLiteral(ev.IsTwoWay)}),\r\n");
                    }
                    sb.Append("        ],\r\n");
                }

                // Methods
                if (contract.Methods.Length == 0)
                {
                    sb.Append("        Methods: []);\r\n");
                }
                else
                {
                    sb.Append("        Methods:\r\n");
                    sb.Append("        [\r\n");
                    foreach (CompiledMethod method in contract.Methods)
                    {
                        string parametersExpr = method.Parameters.Length == 0
                            ? "[]"
                            : $"[{string.Join(", ", method.Parameters.Select(p => $"new({Quote(p.TypeHtml)}, {Quote(p.Name)}, {Quote(p.DescriptionHtml)})"))}]";
                        string trailingDetails = FormatTrailingMemberDetails(method.RemarksHtml, method.Exceptions);
                        sb.Append($"            new({Quote(method.Signature)}, {Quote(method.WarningSignatureMessage)}, {BoolLiteral(method.IsJsInvokable)}, {parametersExpr}, {Quote(method.ReturnHtml)}, {Quote(method.DescriptionHtml)}{trailingDetails}),\r\n");
                    }
                    sb.Append("        ]);\r\n");
                }
            }

            sb.Append("}\r\n");
            return sb.ToString();
        }

        private static string GenerateSitemapCode(List<NavigationEntry> navigationEntries)
        {
            StringBuilder sb = new(4 * 1024);
            AppendHeader(sb);
            sb.Append("#nullable enable\r\n\r\n");
            sb.Append("using Cropper.Blazor.Shared.Attributes;\r\n");
            sb.Append("using Cropper.Blazor.Shared.Models;\r\n\r\n");
            sb.Append("namespace Cropper.Blazor.Client.Pages;\r\n\r\n");

            foreach (NavigationEntry entry in navigationEntries)
            {
                string priority = entry.RouteKey == nameof(CropperComponent) ? "0.8" : "0.7";
                sb.Append($"[SitemapUrl(changeFreq: ChangeFreq.Daily, priority: {priority}, url: \"/api/{entry.RouteKey}\")]\r\n");
            }

            sb.Append("public partial class DataContract\r\n");
            sb.Append("{\r\n");
            sb.Append("}\r\n");
            return sb.ToString();
        }

        private static void AppendHeader(StringBuilder sb)
        {
            sb.Append("//-----------------------------------------------------------------------\r\n");
            sb.Append("// This file is autogenerated\r\n");
            sb.Append("// Any changes to this file will be overwritten on build\r\n");
            sb.Append("// <auto-generated />\r\n");
            sb.Append("//-----------------------------------------------------------------------\r\n\r\n");
        }

        private static string FormatTypeLinksArray(CompiledTypeLink[] links)
        {
            if (links.Length == 0)
            {
                return "[]";
            }

            return $"[{string.Join(", ", links.Select(l => $"new({Quote(l.DisplayText)}, {NullableQuote(l.Href)}, {BoolLiteral(l.IsExternal)})"))}]";
        }

        private static string FormatParametersArray(CompiledParameter[] parameters)
        {
            if (parameters.Length == 0)
            {
                return "[]";
            }

            return $"[{string.Join(", ", parameters.Select(p => $"new({Quote(p.TypeHtml)}, {Quote(p.Name)}, {Quote(p.DescriptionHtml)})"))}]";
        }

        private static string FormatPropertyTrailingDetails(
            string remarksHtml,
            CompiledException[] exceptions,
            string? jsonPropertyName)
        {
            if (string.IsNullOrEmpty(remarksHtml) && exceptions.Length == 0 && string.IsNullOrEmpty(jsonPropertyName))
            {
                return string.Empty;
            }

            string exceptionsExpr = exceptions.Length == 0
                ? "null"
                : $"[{string.Join(", ", exceptions.Select(e => $"new({Quote(e.TypeName)}, {NullableQuote(e.Href)}, {Quote(e.DescriptionHtml)})"))}]";

            if (!string.IsNullOrEmpty(jsonPropertyName))
            {
                return $", {Quote(remarksHtml)}, {exceptionsExpr}, {Quote(jsonPropertyName)}";
            }

            return FormatTrailingMemberDetails(remarksHtml, exceptions);
        }

        private static string FormatTrailingMemberDetails(string remarksHtml, CompiledException[] exceptions)
        {
            if (string.IsNullOrEmpty(remarksHtml) && exceptions.Length == 0)
            {
                return string.Empty;
            }

            if (exceptions.Length == 0)
            {
                return $", {Quote(remarksHtml)}";
            }

            string exceptionsExpr = $"[{string.Join(", ", exceptions.Select(e => $"new({Quote(e.TypeName)}, {NullableQuote(e.Href)}, {Quote(e.DescriptionHtml)})"))}]";
            return $", {Quote(remarksHtml)}, {exceptionsExpr}";
        }

        private static string BoolLiteral(bool value) => value ? "true" : "false";

        private static string NullableQuote(string? value) => value is null ? "null" : Quote(value);

        private static string Quote(string value)
        {
            StringBuilder sb = new(value.Length + 2);
            sb.Append('"');
            foreach (char ch in value)
            {
                switch (ch)
                {
                    case '\\':
                        sb.Append("\\\\");
                        break;
                    case '"':
                        sb.Append("\\\"");
                        break;
                    case '\r':
                        sb.Append("\\r");
                        break;
                    case '\n':
                        sb.Append("\\n");
                        break;
                    case '\t':
                        sb.Append("\\t");
                        break;
                    default:
                        sb.Append(ch);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        private static void WriteIfChanged(string path, string content)
        {
            string existing = File.Exists(path) ? File.ReadAllText(path) : string.Empty;
            if (!string.Equals(existing, content, StringComparison.Ordinal))
            {
                File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            }
        }

        [GeneratedRegex(@"\s+")]
        private static partial Regex WhitespaceRegex();

        [GeneratedRegex("<paramref name=\"([^\"]+)\"\\s*/>")]
        private static partial Regex ParamRefRegex();

        [GeneratedRegex("<see langword=\"([^\"]+)\"\\s*/>")]
        private static partial Regex LangwordSeeRegex();

        [GeneratedRegex("<(\\w+) cref=\"([^\"]+)\"\\s*/>")]
        private static partial Regex CrefTagRegex();

        [GeneratedRegex("<(\\w+) href=\"(.*?)\">(.*?)</\\1>")]
        private static partial Regex HrefTagRegex();

        [GeneratedRegex("<c>(.*?)</c>")]
        private static partial Regex XmlCodeTagRegex();

        [GeneratedRegex("`([^`]+)`")]
        private static partial Regex InlineBacktickRegex();

        [GeneratedRegex(@"<exception\s+cref=""([^""]+)""\s*>(.*?)</exception>", RegexOptions.Singleline)]
        private static partial Regex ExceptionElementRegex();
    }
}
