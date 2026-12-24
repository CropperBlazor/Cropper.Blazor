using Cropper.Blazor.Client.Models;
using Cropper.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Pages
{
    public partial class DataContract
    {
        [Parameter]
        public string Name { get; set; } = string.Empty;

        public ApiContractDoc? Contract { get; set; }

        private bool HasName => !string.IsNullOrWhiteSpace(Name);

        protected override void OnParametersSet()
        {
            Contract = ApiDocsCatalog.GetContract(HasName ? Name : nameof(CropperComponent));
            base.OnParametersSet();
        }
    }
}
