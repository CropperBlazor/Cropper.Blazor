using System.Collections.Frozen;
using Cropper.Blazor.Client.Components.Docs;
using Cropper.Blazor.Components;
using Cropper.Blazor.Services;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Pages
{
    public partial class DataContract
    {
        private static readonly FrozenSet<Type> ExcludedInternalServices =
            new Type[]
            {
                typeof(CropperJsInterop),
                typeof(ICropperJsInterop),
                typeof(BaseJsInterop),
                typeof(IBaseJsInterop),
                typeof(UrlImageInterop)
            }.ToFrozenSet();

        [Parameter]
        public string Name { get; set; } = string.Empty;

        public Type? ComponentType { get; set; }

        private bool IsHelper = false;
        private bool IsContract = true;
        private bool? IsComponentContract = null;

        private bool HasName => !string.IsNullOrWhiteSpace(Name);

        protected override void OnParametersSet()
        {
            // RESET state derived from parameters
            IsHelper = false;
            IsContract = true;
            IsComponentContract = null;

            Type? resolvedType = HasName
                ? ApiLink.GetTypeFromComponentLink(Name)
                : typeof(CropperComponent);

            ComponentType = resolvedType is not null && ExcludedInternalServices.Contains(resolvedType)
                ? null
                : resolvedType;

            if (ComponentType is not null && (ComponentType.IsInterface || (ComponentType.IsAbstract && ComponentType.IsSealed)))
            {
                IsHelper = true;
                IsContract = false;
                IsComponentContract = false;
            }
            else if (ComponentType is not null && ComponentType.IsAssignableTo(typeof(IComponent)))
            {
                IsContract = false;
                IsComponentContract = false;
            }
            else if (ComponentType == typeof(ImageReceiver)
                || ComponentType == typeof(CroppedCanvasReceiver)
                || ComponentType == typeof(CropperState))
            {
                IsContract = false;
                IsComponentContract = true;
            }

            base.OnParametersSet();
        }
    }
}
