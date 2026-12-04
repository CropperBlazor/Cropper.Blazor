using System;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Services;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Xunit;

namespace Cropper.Blazor.UnitTests.Services
{
    public class BaseJsInteropService_Should : BunitTestBase
    {
        [Fact]
        public void IsBlazorServer_Should_Return_True_For_RemoteJSRuntime()
        {
            // arrange
            RemoteJSRuntime jsRuntime = new();
            TestBaseJsInterop service = new(jsRuntime, NavigationManager, new CropperJsInteropOptions());

            // act
            bool result = service.IsBlazorServer;

            // assert
            result.Should().BeTrue();
        }

        [Fact]
        public void IsBlazorServer_Should_Return_False_For_OtherJSRuntime()
        {
            // arrange
            TestBaseJsInterop service = new(_testContext.JSInterop.JSRuntime, NavigationManager, new CropperJsInteropOptions());

            // act
            bool result = service.IsBlazorServer;

            // assert
            result.Should().BeFalse();
        }

        private sealed class TestBaseJsInterop : BaseJsInterop
        {
            public TestBaseJsInterop(
                IJSRuntime jsRuntime,
                NavigationManager navigationManager,
                ICropperJsInteropOptions cropperJsInteropOptions) : base(jsRuntime, navigationManager, cropperJsInteropOptions)
            {
            }
        }

        private sealed class RemoteJSRuntime : IJSRuntime
        {
            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
                throw new NotImplementedException();

            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
                throw new NotImplementedException();
        }
    }
}
