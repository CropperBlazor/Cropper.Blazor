using System;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Constants;
using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Services;
using Cropper.Blazor.UnitTests.TestSupport;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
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
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.ImportModule, 1);
        }

        [Theory]
        [InlineData("https://foo.bar.com/", "https://foo.bar.com/demo", "_content/Cropper.Blazor/cropperJsInterop.min.js", "https://foo.bar.com/_content/Cropper.Blazor/cropperJsInterop.min.js")]
        [InlineData("https://foo.bar.com/portal/selfserve/dev/", "https://foo.bar.com/portal/selfserve/dev/users/42", "_content/Cropper.Blazor/cropperJsInterop.min.js", "https://foo.bar.com/portal/selfserve/dev/_content/Cropper.Blazor/cropperJsInterop.min.js")]
        [InlineData("https://foo.bar.com:8443/portal/selfserve/client1/", "https://foo.bar.com:8443/portal/selfserve/client1/profile", "./_content/Cropper.Blazor/cropperJsInterop.min.js", "https://foo.bar.com:8443/portal/selfserve/client1/_content/Cropper.Blazor/cropperJsInterop.min.js")]
        [InlineData("https://foo.bar.com/portal/selfserve/qa/", "https://foo.bar.com/portal/selfserve/qa/", "/_content/Cropper.Blazor/cropperJsInterop.min.js", "https://foo.bar.com/portal/selfserve/qa/_content/Cropper.Blazor/cropperJsInterop.min.js")]
        [InlineData("https://foo.bar.com/portal/selfserve/dev/", "https://foo.bar.com/portal/selfserve/dev/users/42", @"_content\Cropper.Blazor\cropperJsInterop.min.js", "https://foo.bar.com/portal/selfserve/dev/_content/Cropper.Blazor/cropperJsInterop.min.js")]
        [InlineData("https://0.0.0.0/", "https://0.0.0.0/cropper", "_content/Cropper.Blazor/cropperJsInterop.min.js", "https://0.0.0.0/_content/Cropper.Blazor/cropperJsInterop.min.js")]
        public async Task Verify_LoadCropperModuleAsync_When_IsActiveBaseUri_Is_True(
            string appBaseUri,
            string currentPageUri,
            string internalModulePath,
            string expectedModuleUrl)
        {
            // arrange
            TestNavigationManager customNavigation = new(appBaseUri, currentPageUri);
            CropperJsInteropOptions options = new()
            {
                IsActiveBaseUri = true,
                DefaultInternalPathToCropperModule = internalModulePath
            };
            ICropperJsInterop cropperJsInterop = new CropperJsInterop(
                _testContext.JSInterop.JSRuntime,
                customNavigation,
                options);

            SetupCropperModule(expectedModuleUrl);

            // act
            await cropperJsInterop.TryLoadModuleAsync();

            // assert
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.ImportModule, 1);
        }

        [Fact]
        public async Task Throw_InvalidOperationException_When_Both_IsActiveGlobalPath_And_IsActiveBaseUri_Are_True()
        {
            // arrange
            CropperJsInteropOptions options = new()
            {
                IsActiveGlobalPath = true,
                GlobalPathToCropperModule = "https://cdn.example.com/_content/Cropper.Blazor/cropperJsInterop.min.js",
                IsActiveBaseUri = true
            };
            ICropperJsInterop cropperJsInterop = new CropperJsInterop(
                _testContext.JSInterop.JSRuntime,
                NavigationManager,
                options);

            // act
            Func<Task> act = async () => await cropperJsInterop.TryLoadModuleAsync();

            // assert
            await act.Should().ThrowAsync<InvalidOperationException>();
        }

        [Fact]
        public async Task Throw_InvalidOperationException_When_GlobalPath_Is_Empty_And_IsActiveGlobalPath_Is_True()
        {
            // arrange
            CropperJsInteropOptions options = new()
            {
                IsActiveGlobalPath = true,
                GlobalPathToCropperModule = "   "
            };
            ICropperJsInterop cropperJsInterop = new CropperJsInterop(
                _testContext.JSInterop.JSRuntime,
                NavigationManager,
                options);

            // act
            Func<Task> act = async () => await cropperJsInterop.TryLoadModuleAsync();

            // assert
            await act.Should().ThrowAsync<InvalidOperationException>();
        }

        [Fact]
        public async Task Throw_InvalidOperationException_When_DefaultInternalPath_Is_Empty()
        {
            // arrange
            CropperJsInteropOptions options = new()
            {
                DefaultInternalPathToCropperModule = string.Empty
            };
            ICropperJsInterop cropperJsInterop = new CropperJsInterop(
                _testContext.JSInterop.JSRuntime,
                NavigationManager,
                options);

            // act
            Func<Task> act = async () => await cropperJsInterop.TryLoadModuleAsync();

            // assert
            await act.Should().ThrowAsync<InvalidOperationException>();
        }

        private sealed class TestNavigationManager : NavigationManager
        {
            public TestNavigationManager(string baseUri, string uri)
            {
                Initialize(baseUri, uri);
            }

            protected override void NavigateToCore(string uri, bool forceLoad)
            {
                Uri = ToAbsoluteUri(uri).ToString();
            }
        }
    }
}
