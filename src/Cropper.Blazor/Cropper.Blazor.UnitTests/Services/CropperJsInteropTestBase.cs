using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Services;
using Cropper.Blazor.UnitTests.TestSupport;

namespace Cropper.Blazor.UnitTests.Services
{
    public abstract class CropperJsInteropTestBase : JsInteropTestBase
    {
        protected readonly ICropperJsInterop _cropperJsInterop;

        protected CropperJsInteropTestBase()
        {
            _cropperJsInterop = new CropperJsInterop(
                _testContext.JSInterop.JSRuntime,
                NavigationManager,
                new CropperJsInteropOptions());
        }
    }
}
