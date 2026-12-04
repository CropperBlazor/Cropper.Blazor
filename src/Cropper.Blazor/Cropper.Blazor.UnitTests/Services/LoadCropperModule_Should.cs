using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Services;
using Cropper.Blazor.UnitTests.TestSupport;
using Xunit;

namespace Cropper.Blazor.UnitTests.Services
{
    public class LoadCropperModule_Should : JsInteropTestBase
    {
        public static TheoryData<string, CropperJsInteropOptions, string> TestData_LoadCropperModule()
        {
            TheoryData<string, CropperJsInteropOptions, string> data = new();
            string[] origins =
            {
                "http://localhost",
                "https://localhost",
                "https://localhost:5001",
                "http://cropperblazor.github.io",
                "https://cropperblazor.github.io",
                "https://cropperblazor.github.io:5001"
            };
            string[] suffixes =
            {
                string.Empty,
                "/",
                "/testPath",
                "/testPath/"
            };

            CropperJsInteropOptions defaultOptions = new();
            const string globalModuleUrl = "https://cropperblazor.github.io:5001/testPath/_content/Cropper.Blazor/cropperJsInterop.min.js";
            CropperJsInteropOptions globalOptions = new()
            {
                IsActiveGlobalPath = true,
                GlobalPathToCropperModule = globalModuleUrl
            };

            foreach (string origin in origins)
            {
                foreach (string suffix in suffixes)
                {
                    string pageUrl = $"{origin}{suffix}";
                    data.Add(pageUrl, defaultOptions, $"{origin}/{PathToCropperModule}");
                    data.Add(pageUrl, globalOptions, globalModuleUrl);
                }
            }

            return data;
        }

        [Theory]
        [MemberData(nameof(TestData_LoadCropperModule))]
        public async Task Verify_LoadCropperModuleAsync(
            string pathToCropperModule,
            CropperJsInteropOptions cropperJsInteropOptions,
            string expectedPathToCropperModule)
        {
            // arrange
            ICropperJsInterop cropperJsInterop = new CropperJsInterop(
                _testContext.JSInterop.JSRuntime,
                NavigationManager,
                cropperJsInteropOptions);

            NavigationManager.NavigateTo(pathToCropperModule);
            SetupCropperModule(expectedPathToCropperModule);

            // act
            await cropperJsInterop.TryLoadModuleAsync();

            // assert
            _testContext.JSInterop.VerifyInvoke("import", 1);
        }
    }
}
