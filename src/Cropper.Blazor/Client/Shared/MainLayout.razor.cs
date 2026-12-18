using Cropper.Blazor.Client.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Cropper.Blazor.Client.Shared
{
    public partial class MainLayout : LayoutComponentBase, IDisposable
    {
        private MudThemeProvider MudThemeProviderRef = null!;

        [Inject]
        private LayoutService LayoutService { get; set; } = null!;


        protected override void OnInitialized()
        {
            LayoutService.MajorUpdateOccured += OnMajorUpdateOccured;
            base.OnInitialized();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                var dark = await MudThemeProviderRef.GetSystemDarkModeAsync();

                LayoutService.UpdateDarkModeState(dark);

                await LayoutService.ApplyUserPreferencesAsync();

                await MudThemeProviderRef.WatchSystemDarkModeAsync(LayoutService.OnSystemModeChangedAsync);

                StateHasChanged();
            }

            await base.OnAfterRenderAsync(firstRender);
        }

        public void Dispose()
        {
            LayoutService.MajorUpdateOccured -= OnMajorUpdateOccured;
            GC.SuppressFinalize(this);
        }

        private void OnMajorUpdateOccured(object? sender, EventArgs e) => StateHasChanged();
    }
}
