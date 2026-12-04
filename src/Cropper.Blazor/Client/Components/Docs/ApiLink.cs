using System.Reflection;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events;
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
        private static readonly Dictionary<Type, string> _specialCaseComponents =
            new()
            {
                [typeof(CropperComponent)] = "cropper-component"
            };

        private static readonly HashSet<Type> _linkedTypes =
        [
            typeof(Options),
            typeof(CanvasElementOptions),
            typeof(ImageElementOptions),
            typeof(SelectionElementOptions),
            typeof(ShadeElementOptions),
            typeof(HandleElementOptions),
            typeof(ResizeHandleElementOptions),
            typeof(GridElementOptions),
            typeof(CrosshairElementOptions),
            typeof(CropperJsInteropOptions),
            typeof(ICropperJsInteropOptions),
            typeof(SetDataOptions),
            typeof(SetCanvasDataOptions),
            typeof(SetCropBoxDataOptions),
            typeof(GetCroppedCanvasOptions),
            typeof(CropperComponentType),
            typeof(CropperAction),
            typeof(CropperHandleElementTarget),
            typeof(CropperSelectionData),
            typeof(CropperState),
            typeof(CropperViewer),
            typeof(DragMode),
            typeof(ImageSmoothingQuality),
            typeof(OriginalEvent),
            typeof(RenderFragment),
            typeof(IJSObjectReference),
            typeof(ImageReceiver),
            typeof(CroppedCanvasReceiver),
            typeof(CropperImageFit),
            typeof(CroppedCanvas),
            typeof(ImageProcessingException)
        ];

        public static string GetComponentLinkFor(Type type)
        {
            return $"components/{GetComponentName(type)}";
        }

        private static string GetComponentName(Type type)
        {
            if (!_specialCaseComponents.TryGetValue(type, out string? component))
            {
                component = new string(type.ToString().Replace("Cropper.Blazor", "").TakeWhile(c => c != '`').ToArray())
                    .ToLowerInvariant();
            }

            return component;
        }

        public static Type? GetTypeFromComponentLink(string component)
        {
            if (component.Contains('#') == true)
            {
                component = component[..component.IndexOf('#')];
            }

            if (string.IsNullOrEmpty(component))
            {
                return null;
            }

            Assembly assembly = typeof(CropperComponent).Assembly;
            Type[] types = assembly.GetExportedTypes();

            foreach (Type x in types)
            {
                if (new string(x.Name.TakeWhile(c => c != '`').ToArray()).Equals($"{component}", StringComparison.InvariantCultureIgnoreCase))
                {
                    if (x.Name.Contains('`'))
                    {
                        return x;
                    }
                    else if (x.Name.Equals($"{component}", StringComparison.InvariantCultureIgnoreCase))
                    {
                        return x;
                    }
                }
            }

            return null;
        }

        public static string GetContextType(this Type type)
        {
            if (_linkedTypes.Contains(type))
            {
                return type.Name.CreateLink();
            }

            return string.Empty;
        }
    }
}
