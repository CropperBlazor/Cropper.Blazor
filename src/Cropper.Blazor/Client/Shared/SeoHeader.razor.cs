using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Shared
{
    public partial class SeoHeader
    {
        private const string ProductionOrigin = "https://cropperblazor.github.io/";

        [Inject]
        private NavigationManager NavigationManager { get; set; } = null!;

        [Parameter]
        public IEnumerable<string> Keywords { get; set; } = [];

        [Parameter]
        public string? Overview { get; set; }

        [Parameter]
        public string? Title { get; set; }

        private string GetCanonicalUrl()
        {
            string relativePath = NavigationManager
                .ToBaseRelativePath(NavigationManager.Uri)
                .Split(['?', '#'], 2)[0]
                .TrimStart('/');

            return string.IsNullOrEmpty(relativePath)
                ? ProductionOrigin
                : $"{ProductionOrigin}{relativePath}";
        }

        private string GetKeywords()
        {
            List<string> keywords =
            [
                "Cropper.Blazor",
                "Blazor.Cropper",
                "cropper",
                "blazor",
                "component",
                "crop-image",
                "cropperjs",
                "Cropper.js",
                "Cropper.js v2",
                "Blazor Components",
                "Blazor Library",
                "Blazor Cropper",
                "Cropper",
                "Image",
                "Crop",
                "Resize",
                "image-cropper",
                "csharp",
                "blazor-cropper",
                ".net",
                ".net core",
                "pwa",
                "webassembly",
                "blazor image editor",
                "image editor",
                "blazor image",
                "free image cropper",
                "online cropper",
                "photo cropper",
                "cropper-element",
                "avatar cropper",
                "image cropper",
                "resize image",
                "photo resizer",
                "blazor online cropper",
                "blazor free image cropper",
                "blazor photo cropper",
                "blazor avatar cropper",
                "blazor image cropper",
                "blazor resize image",
                "blazor photo resizer",
                "Canvas Cropper",
                "canvas-cropper",
                "image-viewing",
                "Image Viewing",
                "Image View Blazor",
                .. Keywords
            ];

            return string.Join(", ", keywords.Distinct(StringComparer.OrdinalIgnoreCase));
        }

        private string GetSubTitle()
        {
            if (string.IsNullOrWhiteSpace(Overview))
            {
                return string.Empty;
            }

            return Overview.TrimEnd('.') + ".";
        }
    }
}
