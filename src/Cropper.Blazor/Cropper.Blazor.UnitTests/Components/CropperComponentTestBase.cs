using System;
using Bunit;
using Cropper.Blazor.Components;
using Cropper.Blazor.Services;
using Cropper.Blazor.Testing;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Cropper.Blazor.UnitTests.Components
{
    public abstract class CropperComponentTestBase : BunitTestBase
    {
        protected readonly Mock<ICropperJsInterop> _mockCropperJsInterop;

        protected CropperComponentTestBase()
        {
            _mockCropperJsInterop = new Mock<ICropperJsInterop>();
            _testContext.Services.AddSingleton(_mockCropperJsInterop.Object);
        }

        protected IRenderedComponent<CropperComponent> RenderCropper(
            Action<ComponentParameterCollectionBuilder<CropperComponent>>? configure = null)
        {
            return configure is null
                ? _testContext.GetIRenderedComponent<CropperComponent>()
                : _testContext.GetIRenderedComponent(configure);
        }

        protected static ElementReference CreateElementRef() => new(Guid.NewGuid().ToString());

        protected static Guid GetCropperId(IRenderedComponent<CropperComponent> cropperComponent)
        {
            return (Guid)cropperComponent.Instance.GetInstanceField("CropperComponentId");
        }

        protected static void SetIsRendered(IRenderedComponent<CropperComponent> cropperComponent, bool isRendered)
        {
            cropperComponent.Instance.SetInstanceField("IsRendered", isRendered);
        }
    }
}
