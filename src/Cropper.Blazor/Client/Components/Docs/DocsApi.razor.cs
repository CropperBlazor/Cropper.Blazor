using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Reflection;
using Cropper.Blazor.Client.Models;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;
using Cropper.Blazor.Shared.Extensions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace Cropper.Blazor.Client.Components.Docs
{
    public partial class DocsApi
    {
        private sealed record ApiTypeMetadata(
            string ClassDescriptionHtml,
            IReadOnlyList<ApiProperty> Properties,
            bool ShowPropertiesDescription,
            IReadOnlyList<ApiProperty> EventCallbacks,
            IReadOnlyList<ApiMethod> Methods);

        private static readonly ConcurrentDictionary<(Type Type, bool IsContract, bool IsHelper, bool? IsComponentContract), ApiTypeMetadata> MetadataCache = new();
        private static readonly Dictionary<string, object> ExternalLinkAttributes = new() { ["rel"] = "noopener noreferrer" };
        private static readonly int[] MobilePageSizeOptions = [5, 10];
        private static readonly int[] DesktopPageSizeOptions = [10, 20, 50];
        private static readonly FrozenSet<string> HiddenMethods = FrozenSet.ToFrozenSet(
        [
            "ToString",
            "GetType",
            "GetHashCode",
            "Equals",
            "SetParametersAsync",
            "ReferenceEquals"
        ], StringComparer.Ordinal);

        [Parameter] public Type? Type { get; set; }
        [Parameter] public bool IsContract { get; set; } = false;
        [Parameter] public bool IsHelper { get; set; } = false;
        [Parameter] public bool? IsComponentContract { get; set; } = null;
        [Inject] NavigationManager NavigationManager { get; set; } = null!;

        public DocsPage? DocsPage { get; set; }

        private ApiTypeMetadata? CurrentMetadata;

        protected override void OnParametersSet()
        {
            CurrentMetadata = Type is null
                ? null
                : MetadataCache.GetOrAdd(
                    (Type, IsContract, IsHelper, IsComponentContract),
                    static key => BuildMetadata(key.Type, key.IsContract, key.IsComponentContract));
        }

        private static ApiTypeMetadata BuildMetadata(Type type, bool isContract, bool? isComponentContract)
        {
            string saveTypename = DocStrings.GetSaveTypename(type);
            string classDescription = GetClassDescription(type, saveTypename);
            string classDescriptionHtml = AnalyseMethodDocumentation(classDescription, "summary");

            (List<ApiProperty> properties, List<ApiProperty> eventCallbacks) = BuildPropertiesAndEventCallbacks(type, saveTypename, isContract, isComponentContract);
            bool showPropertiesDescription = properties.All(p => !string.IsNullOrWhiteSpace(p.Description));
            List<ApiMethod> methods = BuildMethods(type, saveTypename, isContract, isComponentContract);

            return new ApiTypeMetadata(classDescriptionHtml, properties, showPropertiesDescription, eventCallbacks, methods);
        }

        private (string? Href, string? Desc) GetHrefPageWithDesc()
        {
            if (Type == typeof(CropperComponent))
            {
                return ("examples/cropperusage", "");
            }
            else if (Type == typeof(CropperViewer) || Type == typeof(CropperState))
            {
                return ("examples/preview", "See live CropperViewer preview examples.");
            }
            else if (Type == typeof(CroppedCanvasReceiver))
            {
                return ("examples/cropping#pull-based-croppedcanvasreceiver", "See 'Pull-Based CroppedCanvasReceiver' and 'Crop a polygon image' examples.");
            }
            else if (Type == typeof(ImageReceiver))
            {
                return ("examples/cropping#zero-copy-object-url-export-revocation", "See 'Zero-Copy Object URL Export', 'Replace image', or 'Rebuild cropper' non-blocking ImageReceiver examples.");
            }
            else if (Type is not null && Type.IsAssignableTo(typeof(IComponent)))
            {
                return ("demo", "Explore custom element options live in the interactive Studio Demo.");
            }

            return (null, null);
        }

        private static string GetClassDescription(Type type, string saveTypename)
        {
            if (type.IsClass)
            {
                return DocStrings.GetClassDescription(saveTypename) ?? string.Empty;
            }
            else if (type.IsInterface)
            {
                return DocStrings.GetInterfaceDescription(saveTypename) ?? string.Empty;
            }
            else if (type.IsEnum)
            {
                return DocStrings.GetEnumDescription(type.Name) ?? string.Empty;
            }

            return string.Empty;
        }

        private static List<ApiMethod> BuildMethods(Type type, string saveTypename, bool isContract, bool? isComponentContract)
        {
            if (isContract)
            {
                return [];
            }

            List<ApiMethod> methods = [];

            foreach (MethodInfo info in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.FlattenHierarchy | BindingFlags.Static).OrderBy(x => x.Name))
            {
                if (!HiddenMethods.Contains(info.Name) &&
                    !info.Name.StartsWith("get_", StringComparison.Ordinal) &&
                    !info.Name.StartsWith("set_", StringComparison.Ordinal))
                {
                    bool isJsInvokable = info.IsDefined(typeof(JSInvokableAttribute), true);
                    ObsoleteAttribute? obsoleteAttr = info.GetCustomAttribute<ObsoleteAttribute>(true);

                    methods.Add(new ApiMethod
                    {
                        MethodInfo = info,
                        IsJsInvokable = isJsInvokable,
                        WarningSignatureMessage = obsoleteAttr?.Message,
                        Return = info.ReturnParameter,
                        Signature = info.GetSignature(),
                        Parameters = info.GetParameters(),
                        Documentation = DocStrings.GetMemberDescription(saveTypename, info, isContract, isComponentContract) ?? string.Empty
                    });
                }
            }

            return methods;
        }

        private static bool IsEventCallback(PropertyInfo propertyInfo)
        {
            string fullName = propertyInfo.PropertyType.FullName ?? string.Empty;
            string name = propertyInfo.PropertyType.Name;

            return (name.Contains("EventCallback", StringComparison.Ordinal) && fullName.Contains(typeof(EventCallback).Namespace ?? string.Empty, StringComparison.Ordinal))
                || (name.Contains("Action", StringComparison.Ordinal) && fullName.Contains(typeof(Action).Namespace ?? string.Empty, StringComparison.Ordinal))
                || (name.Contains("Func", StringComparison.Ordinal) && fullName.Contains(typeof(Func<>).Namespace ?? string.Empty, StringComparison.Ordinal));
        }

        private static (List<ApiProperty> Properties, List<ApiProperty> EventCallbacks) BuildPropertiesAndEventCallbacks(
            Type type,
            string saveTypename,
            bool isContract,
            bool? isComponentContract)
        {
            List<ApiProperty> properties = [];
            List<ApiProperty> eventCallbacks = [];

            if (type.IsEnum)
            {
                foreach (object info in Enum.GetValues(type))
                {
                    string? enumDisplayStatus = Convert.ChangeType(info, type).ToString();
                    properties.Add(ToApiProperty(type, enumDisplayStatus, ((int)info).ToString()));
                }

                return (properties, eventCallbacks);
            }

            IEnumerable<PropertyInfo> propertyInfos = isContract || isComponentContract == true || type.IsInterface
                ? type.GetPropertyInfos()
                : type.GetPropertyInfosWithAttribute<ParameterAttribute>();

            bool isOpenJsEventData = type == typeof(JSEventData<>);
            object? sampleInstance = null;
            bool sampleInstanceInitialized = false;
            HashSet<string>? twoWayPropertyNames = null;

            foreach (PropertyInfo info in propertyInfos.OrderBy(x => x.Name))
            {
                if (IsEventCallback(info))
                {
                    if (!isContract && (isComponentContract == true || info.IsDefined(typeof(ParameterAttribute), true)))
                    {
                        eventCallbacks.Add(new ApiProperty
                        {
                            Name = info.Name,
                            PropertyInfo = info,
                            Default = string.Empty,
                            Description = DocStrings.GetMemberDescription(saveTypename, info, isContract, isComponentContract) ?? string.Empty,
                            IsTwoWay = info.Name.EndsWith("Changed", StringComparison.Ordinal),
                            Type = info.PropertyType,
                        });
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

                    object? defaultValue = isOpenJsEventData
                        ? sampleInstance
                        : sampleInstance is null
                            ? null
                            : info.GetValue(sampleInstance);

                    properties.Add(new ApiProperty
                    {
                        Name = info.Name,
                        PropertyInfo = info,
                        Default = defaultValue,
                        IsTwoWay = false,
                        Description = DocStrings.GetMemberDescription(saveTypename, info, isContract, isComponentContract) ?? string.Empty,
                        Type = info.PropertyType
                    });
                }
            }

            if (twoWayPropertyNames is not null)
            {
                foreach (ApiProperty property in properties)
                {
                    if (twoWayPropertyNames.Contains(property.Name))
                    {
                        property.IsTwoWay = true;
                    }
                }
            }

            return (properties, eventCallbacks);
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

            throw new InvalidOperationException("Unsupported type");
        }

        private static ApiProperty ToApiProperty(Type type, string? enumDisplayStatus, string value)
        {
            return new ApiProperty
            {
                Name = enumDisplayStatus ?? string.Empty,
                PropertyInfo = null,
                Default = value,
                Description = DocStrings.GetEnumValueDescription(type.Name, enumDisplayStatus) ?? string.Empty,
                Type = type
            };
        }

        private static string AnalyseMethodDocumentation(string? documentation, string occurrence, string parameter = "")
        {
            if (string.IsNullOrEmpty(documentation))
            {
                return string.Empty;
            }

            string startTag = string.IsNullOrEmpty(parameter)
                ? $"<{occurrence}>"
                : $"<{occurrence} name=\"{parameter}\">";

            int startIndex = documentation.IndexOf(startTag, StringComparison.Ordinal);
            if (startIndex < 0)
            {
                return string.Empty;
            }

            int contentStart = startIndex + startTag.Length;
            string endTag = $"</{occurrence}>";
            int endIndex = documentation.IndexOf(endTag, contentStart, StringComparison.Ordinal);
            if (endIndex < 0)
            {
                return string.Empty;
            }

            return documentation.AsSpan(contentStart, endIndex - contentStart)
                .Trim()
                .ToString()
                .Replace("&gt;", ">", StringComparison.Ordinal)
                .Replace("&lt;", "<", StringComparison.Ordinal);
        }

        private async Task OnPageChanged(int newPage)
        {
            if (DocsPage?.ContentNavigation is not null)
            {
                await DocsPage.ContentNavigation.ScrollToSection(new Uri(NavigationManager.BaseUri + "/api#methods"));
            }
        }

        #region Grouping properties

        private enum Grouping { Categories, Inheritance, None }

        private readonly Grouping _propertiesGrouping = Grouping.None;

        private TableGroupDefinition<ApiProperty>? PropertiesGroupDefinition => _propertiesGrouping switch
        {
            Grouping.Categories => new() { Selector = (p) => p.PropertyInfo?.GetCustomAttribute<CategoryAttribute>()?.Name ?? "Misc" },
            Grouping.Inheritance => new() { Selector = (p) => p.PropertyInfo is not null ? BaseDefinitionClass(p.PropertyInfo) : typeof(object) },
            _ => null
        };

        // -- Grouping properties by inheritance ------------------------------------------------------------------------------------------

        private static Type BaseDefinitionClass(MethodInfo? m) => m?.GetBaseDefinition().DeclaringType ?? typeof(object);

        private static Type BaseDefinitionClass(PropertyInfo p) => BaseDefinitionClass(p.GetMethod ?? p.SetMethod);  // used for grouping properties

        private static bool IsOverridden(MethodInfo? m) => m is not null && m.GetBaseDefinition().DeclaringType != m.DeclaringType;

        private static bool IsOverridden(PropertyInfo p) => IsOverridden(p.GetMethod ?? p.SetMethod);                // used for the "overridden" chip

        #endregion
    }
}
