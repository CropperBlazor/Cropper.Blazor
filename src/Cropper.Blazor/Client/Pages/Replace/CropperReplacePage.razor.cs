using Cropper.Blazor.Client.Components.Docs;
using Cropper.Blazor.Client.Pages.Replace.Examples;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Pages.Replace
{
    public partial class CropperReplacePage
    {
        private SectionContent ActiveReplaceActive = null!;

        private RenderFragment ReplaceActiveRenderFragment => builder =>
        {
            if (ActiveReplaceActive.ActiveCode == nameof(BasicReplaceImageExample))
            {
                builder.OpenComponent<BasicReplaceImageExample>(1);
                builder.CloseComponent();
            }
            else if (ActiveReplaceActive.ActiveCode == nameof(BasicInputReplaceImageExample))
            {
                builder.OpenComponent<BasicInputReplaceImageExample>(1);
                builder.CloseComponent();
            }
            else
            {
                throw new InvalidOperationException();
            }
        };
    }
}
