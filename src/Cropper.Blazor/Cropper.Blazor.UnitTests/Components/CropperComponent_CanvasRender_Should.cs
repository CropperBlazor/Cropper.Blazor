using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using Cropper.Blazor.Base;
using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Moq;
using Xunit;
using Options = Cropper.Blazor.Models.Options;

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperComponent_CanvasRender_Should : CropperComponentTestBase
    {
        [Fact]
        public async Task Should_Render_CropperComponent_From_Canvas_And_Init_On_DemandAsync()
        {
            // arrange
            const string imageClass = "cropper";
            const string lazyAttributeValue = "lazy";
            Dictionary<string, object> inputAttributes = new()
            {
                { "loading", lazyAttributeValue }
            };
            Options options = new();
            CancellationToken cancellationToken = new();

            // act
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper(builder =>
            {
                builder
                    .Add(p => p.InputAttributes, inputAttributes)
                    .Add(p => p.IsErrorLoadImage, false)
                    .Add(p => p.IsAvailableInitCropper, true)
                    .Add(p => p.Class, imageClass)
                    .Add(p => p.Options, options)
                    .Add(p => p.CropperComponentType, CropperComponentType.Canvas);
            });

            // assert
            IElement canvasElement = cropperComponent.Find($"canvas.{imageClass}");
            ElementReference? elementReference = cropperComponent.Instance.GetCropperElementReference();
            Guid cropperComponentId = GetCropperId(cropperComponent);

            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            elementReference!.Value.Id.Should().NotBeNullOrEmpty();
            canvasElement.ClassName.Should().Be(imageClass);
            canvasElement.GetAttribute("loading").Should().Be(lazyAttributeValue);
            canvasElement.GetAttribute("src").Should().BeNull();
            canvasElement.GetAttribute("blazor:elementreference").Should().Be(elementReference!.Value.Id);

            await cropperComponent.InvokeAsync(async () =>
            {
                await cropperComponent.Instance.InitCropperAsync();

                options.ActiveEvents.Should().BeNull();
                _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                    cropperComponentId,
                    elementReference!.Value,
                    It.Is<Options>(o =>
                        !ReferenceEquals(o, options)
                        && o.CorrelationId == options.CorrelationId
                        && o.ActiveEvents != null
                        && !o.ActiveEvents.Ready
                        && !o.ActiveEvents.CropStart
                        && !o.ActiveEvents.CropMove
                        && !o.ActiveEvents.CropEnd
                        && !o.ActiveEvents.Crop
                        && !o.ActiveEvents.Zoom),
                    It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                    cancellationToken), Times.Once());

                await cropperComponent.Instance.DisposeAsync();
                _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Once());
            });
        }
    }
}
