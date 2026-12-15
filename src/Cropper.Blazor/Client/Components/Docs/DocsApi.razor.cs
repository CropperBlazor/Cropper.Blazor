using Cropper.Blazor.Client.Models;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Components.Docs
{
    public partial class DocsApi
    {
        private static readonly Dictionary<string, object> ExternalLinkAttributes = new() { ["rel"] = "noopener noreferrer" };
        private static readonly int[] MobilePageSizeOptions = [5, 10];
        private static readonly int[] DesktopPageSizeOptions = [10, 20, 50];

        [Parameter]
        public ApiContractDoc? Contract { get; set; }

        [Inject]
        private NavigationManager NavigationManager { get; set; } = null!;

        public DocsPage? DocsPage { get; set; }

        private async Task OnPageChanged(int newPage)
        {
            if (DocsPage?.ContentNavigation is not null)
            {
                await DocsPage.ContentNavigation.ScrollToSection(new Uri(NavigationManager.BaseUri + "/api#methods"));
            }
        }
    }
}
