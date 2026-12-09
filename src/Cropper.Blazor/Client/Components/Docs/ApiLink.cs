using System.Collections.Frozen;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events;
using Cropper.Blazor.Events.CropEndEvent;
using Cropper.Blazor.Events.CropEvent;
using Cropper.Blazor.Events.CropMoveEvent;
using Cropper.Blazor.Events.CropReadyEvent;
using Cropper.Blazor.Events.CropStartEvent;
using Cropper.Blazor.Events.ZoomEvent;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;
using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Shared.Extensions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Client.Components.Docs
{
    public static class ApiLink
    {
        private static readonly FrozenDictionary<Type, string> SpecialCaseComponents =
            new Dictionary<Type, string>
            {
                [typeof(CropperComponent)] = "cropper-component"
            }.ToFrozenDictionary();

        private static readonly FrozenDictionary<string, Type> ExportedTypesByName =
            BuildExportedTypesLookup();

        private static readonly FrozenSet<Type> LinkedTypes =
            new Type[]
            {
                typeof(Options),
                typeof(CanvasElementOptions),
                typeof(ImageElementOptions),
                typeof(SelectionElementOptions),
                typeof(ShadeElementOptions),
                typeof(HandleElementOptions),
                typeof(ResizeHandleElementOptions),
                typeof(GridElementOptions),
                typeof(CrosshairElementOptions),
                typeof(ViewerElementOptions),
                typeof(CropperJsInteropOptions),
                typeof(ICropperJsInteropOptions),
                typeof(SetDataOptions),
                typeof(SetCanvasDataOptions),
                typeof(SetCropBoxDataOptions),
                typeof(GetCroppedCanvasOptions),
                typeof(CropperComponentType),
                typeof(CropperAction),
                typeof(CropperHandleElementTarget),
                typeof(CropperViewerResize),
                typeof(CropperData),
                typeof(CropperSelectionData),
                typeof(ImageData),
                typeof(ContainerData),
                typeof(CanvasData),
                typeof(CropBoxData),
                typeof(CropperState),
                typeof(CropperViewer),
                typeof(DragMode),
                typeof(ImageSmoothingQuality),
                typeof(ActionEvent),
                typeof(OriginalEvent),
                typeof(CropEvent),
                typeof(CropStartEvent),
                typeof(CropMoveEvent),
                typeof(CropEndEvent),
                typeof(CropReadyEvent),
                typeof(ZoomEvent),
                typeof(CropperCanvasActionEvent),
                typeof(CropperImageTransformEvent),
                typeof(CropperSelectionChangeEvent),
                typeof(RenderFragment),
                typeof(IJSObjectReference),
                typeof(ImageReceiver),
                typeof(CroppedCanvasReceiver),
                typeof(CropperImageFit),
                typeof(CroppedCanvas),
                typeof(ImageProcessingException)
            }.ToFrozenSet();

        public static string GetComponentLinkFor(Type type)
        {
            return $"components/{GetComponentName(type)}";
        }

        private static string GetComponentName(Type type)
        {
            if (!SpecialCaseComponents.TryGetValue(type, out string? component))
            {
                string typeName = type.ToString().Replace("Cropper.Blazor", string.Empty);
                int genericSeparatorIndex = typeName.IndexOf('`');
                component = (genericSeparatorIndex >= 0 ? typeName[..genericSeparatorIndex] : typeName)
                    .ToLowerInvariant();
            }

            return component;
        }

        public static Type? GetTypeFromComponentLink(string component)
        {
            int anchorIndex = component.IndexOf('#');
            if (anchorIndex >= 0)
            {
                component = component[..anchorIndex];
            }

            if (string.IsNullOrEmpty(component))
            {
                return null;
            }

            return ExportedTypesByName.TryGetValue(component, out Type? resolvedType)
                ? resolvedType
                : null;
        }

        public static string GetContextType(this Type type)
        {
            if (LinkedTypes.Contains(type))
            {
                return type.Name.CreateLink();
            }

            return string.Empty;
        }

        private static FrozenDictionary<string, Type> BuildExportedTypesLookup()
        {
            Dictionary<string, Type> lookup = new(StringComparer.OrdinalIgnoreCase);

            foreach (Type type in typeof(CropperComponent).Assembly.GetExportedTypes())
            {
                int genericSeparatorIndex = type.Name.IndexOf('`');
                string key = genericSeparatorIndex >= 0 ? type.Name[..genericSeparatorIndex] : type.Name;
                lookup.TryAdd(key, type);
            }

            return lookup.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
        }
    }
}
