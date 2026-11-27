using Cropper.Blazor.Client.Components.Docs;
using Cropper.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Pages
{
    public partial class DataContract
    {
        [Parameter]
        public string Name { get; set; }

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

            ComponentType = HasName
                ? ApiLink.GetTypeFromComponentLink(Name)
                : typeof(CropperComponent);

            if (ComponentType is not null && ComponentType.IsInterface)
            {
                IsHelper = true;
                IsContract = false;
                IsComponentContract = false;
            }
            else if (ComponentType == typeof(CropperComponent))
            {
                IsContract = false;
                IsComponentContract = false;
            }
            else if (ComponentType == typeof(ImageReceiver) || ComponentType == typeof(CroppedCanvasReceiver) || ComponentType == typeof(ImageUrlReceiver))
            {
                IsContract = false;
                IsComponentContract = true;
            }

            base.OnParametersSet();
        }
    }
}
