using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace Cropper.Blazor.Client.Pages
{
    public partial class Index
    {
        private const string InstallPackageCommand = "dotnet add package Cropper.Blazor";

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = null!;

        [Inject]
        private ISnackbar Snackbar { get; set; } = null!;

        public Dictionary<string, object> LogoInputAttributes { get; set; } =
            new Dictionary<string, object>()
            {
                { "loading", "eager" },
                { "fetchpriority", "high" },
                { "decoding", "async" },
                { "width", "200" },
                { "height", "200" }
            };

        private bool _installCommandCopied;

        private async Task CopyInstallCommandAsync()
        {
            try
            {
                await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", InstallPackageCommand);
                _installCommandCopied = true;
                Snackbar.Add("Copied install command to clipboard.", Severity.Success);
            }
            catch (JSException)
            {
                Snackbar.Add("Copy failed. You can select and copy the command manually.", Severity.Info);
            }
            catch (TaskCanceledException)
            {
                // Ignore cancellation during navigation/teardown.
            }
        }
    }
}
