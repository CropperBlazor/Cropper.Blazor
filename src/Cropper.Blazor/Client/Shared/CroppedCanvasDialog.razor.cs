using Cropper.Blazor.Client.Extensions;
using Cropper.Blazor.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Client.Shared
{
    public partial class CroppedCanvasDialog : IAsyncDisposable
    {
        [Parameter]
        [System.ComponentModel.DataAnnotations.Required]
        public string Src { get; set; } = null!;

        [Parameter]
        public string FileExtension { get; set; } = "png";

        [Parameter]
        public string? ExportSummary { get; set; }

        [Inject] private IJSRuntime? JSRuntime { get; set; }
        [Inject] private IUrlImageInterop UrlImageInterop { get; set; } = null!;

        public async Task DownloadImageSrcAsync()
        {
            await JSRuntime.TryInvokeVoidAsync(
                "downloadFromUrl",
                new { Url = Src, FileName = $"{Guid.NewGuid()}.{FileExtension}" });
        }

        public Dictionary<string, object> CroppedImageInputAttributes { get; set; } =
            new Dictionary<string, object>()
            {
                { "loading", "lazy" },
                { "alt", "Cropped image" }
            };

        public async ValueTask DisposeAsync()
        {
            await UrlImageInterop.RevokeObjectUrlAsync(Src);
        }
    }
}
