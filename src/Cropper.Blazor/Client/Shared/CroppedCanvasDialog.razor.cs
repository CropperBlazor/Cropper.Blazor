using Cropper.Blazor.Services;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Shared
{
    public partial class CroppedCanvasDialog : IAsyncDisposable
    {
        private readonly string _fileId = Guid.NewGuid().ToString();

        [Parameter]
        [System.ComponentModel.DataAnnotations.Required]
        public string Src { get; set; } = null!;

        [Parameter]
        public string FileExtension { get; set; } = "png";

        [Parameter]
        public string? ExportSummary { get; set; }

        [Inject] private IUrlImageInterop UrlImageInterop { get; set; } = null!;

        private string DownloadFileName => $"{_fileId}.{FileExtension}";

        public Dictionary<string, object> CroppedImageInputAttributes { get; set; } =
            new Dictionary<string, object>()
            {
                { "loading", "lazy" },
                { "alt", "Cropped image" }
            };

        public async ValueTask DisposeAsync()
        {
            await UrlImageInterop.RevokeObjectUrlAsync(Src);
            GC.SuppressFinalize(this);
        }
    }
}
