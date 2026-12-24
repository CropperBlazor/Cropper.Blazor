using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bogus;
using Bunit;
using Cropper.Blazor.Base;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events;
using Cropper.Blazor.Events.CropEndEvent;
using Cropper.Blazor.Events.CropEvent;
using Cropper.Blazor.Events.CropMoveEvent;
using Cropper.Blazor.Events.CropReadyEvent;
using Cropper.Blazor.Events.CropStartEvent;
using Cropper.Blazor.Events.ZoomEvent;
using Cropper.Blazor.Models;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Moq;
using Xunit;
using ErrorEventArgs = Microsoft.AspNetCore.Components.Web.ErrorEventArgs;
using Options = Cropper.Blazor.Models.Options;

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperComponent_ErrorAndParameters_Should : CropperComponentTestBase
    {
        [Fact]
        public void Should_Render_CropperComponent_With_ErrorLoadImage_Parameter()
        {
            // arrange
            string errorLoadImageClass = "cropper-error-load";
            string lazyAttributeValue = "lazy";
            Dictionary<string, object> inputAttributes = new()
            {
                { "loading", lazyAttributeValue },
                { "Attribute_TEST", "TEST_VALUE" },
                { "src", "new_src" }
            };
            string errorLoadImageSrcAttributeValue = "https://cropper/not-found-image.jpg";

            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.ErrorLoadImageClass, errorLoadImageClass)
                    .Add(p => p.InputAttributes, inputAttributes)
                    .Add(p => p.ErrorLoadImageSrc, errorLoadImageSrcAttributeValue)
                    .Add(p => p.IsErrorLoadImage, true);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent =
                _testContext.GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"img.{errorLoadImageClass}");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();

            elementReference.Should().BeNull();
            expectedElement.ClassName.Should().Be(errorLoadImageClass);
            expectedElement.GetAttribute("loading").Should().Be(lazyAttributeValue);
            expectedElement.GetAttribute("src").Should().Be(errorLoadImageSrcAttributeValue);
            expectedElement.GetAttribute("Attribute_TEST").Should().Be("TEST_VALUE");
            expectedElement.GetAttribute("blazor:elementreference").Should().BeNullOrEmpty();

            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                It.IsAny<Guid>(),
                It.IsAny<ElementReference>(),
                It.IsAny<Options>(),
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                It.IsAny<CancellationToken>()), Times.Never());
        }

        [Fact]
        public void Should_Render_CropperComponent_With_ErrorLoadImageContent_Parameter()
        {
            // arrange
            RenderFragment errorLoadImageContent = builder =>
            {
                builder.OpenElement(0, "div");
                builder.AddAttribute(1, "class", "error-img");
                builder.CloseElement();
            };
            Dictionary<string, object> inputAttributes = new()
            {
                { "loading", "lazy" },
                { "Attribute_TEST", "TEST_VALUE" },
                { "src", "new_src" }
            };

            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.ErrorLoadImageContent, errorLoadImageContent)
                    .Add(p => p.InputAttributes, inputAttributes)
                    .Add(p => p.IsErrorLoadImage, true);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent =
                _testContext.GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find("div.error-img");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();

            elementReference.Should().BeNull();
            expectedElement.ClassName.Should().Be("error-img");

            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                It.IsAny<Guid>(),
                It.IsAny<ElementReference>(),
                It.IsAny<Options>(),
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                It.IsAny<CancellationToken>()), Times.Never());
        }

        [Fact]
        public void Should_Not_Render_CropperComponent_With_IsNotAvailableInitCropper_Parameter()
        {
            // arrange
            string errorLoadImageClass = "cropper-error-load";
            string lazyAttributeValue = "lazy";
            Dictionary<string, object> inputAttributes = new()
            {
                { "loading", lazyAttributeValue },
                { "Attribute_TEST", "TEST_VALUE" },
                { "src", "new_src" }
            };
            string errorLoadImageSrcAttributeValue = "https://cropper/not-found-image.jpg";

            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.ErrorLoadImageClass, errorLoadImageClass)
                    .Add(p => p.InputAttributes, inputAttributes)
                    .Add(p => p.ErrorLoadImageSrc, errorLoadImageSrcAttributeValue)
                    .Add(p => p.IsErrorLoadImage, true)
                    .Add(p => p.IsAvailableInitCropper, false);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"img.{errorLoadImageClass}");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();

            elementReference.Should().BeNull();
            expectedElement.ClassName.Should().Be(errorLoadImageClass);
            expectedElement.GetAttribute("loading").Should().Be(lazyAttributeValue);
            expectedElement.GetAttribute("src").Should().Be(errorLoadImageSrcAttributeValue);
            expectedElement.GetAttribute("Attribute_TEST").Should().Be("TEST_VALUE");
            expectedElement.GetAttribute("blazor:elementreference").Should().BeNullOrEmpty();

            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                It.IsAny<Guid>(),
                It.IsAny<ElementReference>(),
                It.IsAny<Options>(),
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                It.IsAny<CancellationToken>()), Times.Never());
        }

        [Fact]
        public void Should_Render_CropperComponent_With_IsNotAvailableInitCropper_Parameter_With_OnLoadImageHandler()
        {
            // arrange
            CancellationToken cancellationToken = new();
            ProgressEventArgs progressEventArgs = new();
            Options options = new();
            int countCallsOnLoadImageHandler = 0;

            Action onLoadImageHandler = () =>
            {
                countCallsOnLoadImageHandler++;
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper(builder =>
            {
                builder
                    .Add(p => p.Options, options)
                    .Add(p => p.OnLoadImageEvent, onLoadImageHandler)
                    .Add(p => p.IsAvailableInitCropper, false);
            });

            // assert
            IElement expectedElement = cropperComponent.Find("img");
            ElementReference? elementReference = cropperComponent.Instance.GetCropperElementReference();

            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            elementReference!.Value.Id.Should().NotBeNullOrEmpty();
            expectedElement.ClassName.Should().BeNullOrEmpty();
            expectedElement.GetAttribute("src").Should().BeNull();
            expectedElement.GetAttribute("blazor:elementreference").Should().Be(elementReference!.Value.Id);

            countCallsOnLoadImageHandler.Should().Be(0);
            expectedElement.TriggerEvent("onload", progressEventArgs);
            countCallsOnLoadImageHandler.Should().Be(1);
        }

        [Fact]
        public void Should_Render_CropperComponent_With_IsNotAvailableInitCropper_Parameter_With_Empty_OnLoadImageHandler()
        {
            // arrange
            CancellationToken cancellationToken = new();
            ProgressEventArgs progressEventArgs = new();
            Options options = new();

            // act
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper(builder =>
            {
                builder
                    .Add(p => p.Options, options)
                    .Add(p => p.OnLoadImageEvent, null)
                    .Add(p => p.IsAvailableInitCropper, false);
            });

            // assert
            IElement expectedElement = cropperComponent.Find("img");
            ElementReference? elementReference = cropperComponent.Instance.GetCropperElementReference();

            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            elementReference!.Value.Id.Should().NotBeNullOrEmpty();
            expectedElement.ClassName.Should().BeNullOrEmpty();
            expectedElement.GetAttribute("src").Should().BeNull();
            expectedElement.GetAttribute("blazor:elementreference").Should().Be(elementReference!.Value.Id);

            expectedElement.TriggerEvent("onload", progressEventArgs);
        }

        [Theory]
        [InlineData(nameof(CropperComponent.CropperIsCropped))]
        [InlineData(nameof(CropperComponent.CropperIsEnded))]
        [InlineData(nameof(CropperComponent.CropperIsMoved))]
        [InlineData(nameof(CropperComponent.CropperIsStarted))]
        [InlineData(nameof(CropperComponent.CropperIsZoomed))]
        [InlineData(nameof(CropperComponent.IsReady))]
        public void Verify_Method_To_Be_Invokable_From_JS(string methodName)
        {
            JsInvokableAssertions.AssertJsInvokable(typeof(CropperComponent), methodName);
        }

        [Fact]
        public async Task Should_Render_CropperComponent_Without_Action_Parameters_SuccessfulAsync()
        {
            // arrange
            CancellationToken cancellationToken = new();
            ProgressEventArgs progressEventArgs = new Faker<ProgressEventArgs>()
                .Generate();
            Options options = new Faker<Options>()
                .Generate();
            ErrorEventArgs errorEventArgs = new Faker<ErrorEventArgs>()
                .Generate();
            JSEventData<CropReadyEvent> cropReadyEvent = new Faker<JSEventData<CropReadyEvent>>()
                .Generate();
            JSEventData<ZoomEvent> zoomEvent = new Faker<JSEventData<ZoomEvent>>()
                .Generate();
            JSEventData<CropStartEvent> cropStartEvent = new Faker<JSEventData<CropStartEvent>>()
                .Generate();
            JSEventData<CropMoveEvent> cropMoveEvent = new Faker<JSEventData<CropMoveEvent>>()
                .Generate();
            JSEventData<CropEndEvent> cropEndEvent = new Faker<JSEventData<CropEndEvent>>()
                .Generate();
            JSEventData<CropEvent> cropEvent = new Faker<JSEventData<CropEvent>>()
                .Generate();
            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.Options, options)
                    .Add(p => p.OnLoadImageEvent, null)
                    .Add(p => p.OnErrorLoadImageEvent, null);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent =
                _testContext.GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"img");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();
            Guid cropperComponentId = (Guid)cropperComponent.Instance
                .GetInstanceField("CropperComponentId");

            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            elementReference!.Value.Id.Should().NotBeNullOrEmpty();
            expectedElement.ClassName.Should().BeNullOrEmpty();
            expectedElement.GetAttribute("src").Should().BeNull();
            expectedElement.GetAttribute("blazor:elementreference").Should().Be(elementReference!.Value.Id);

            expectedElement.TriggerEvent("onload", progressEventArgs);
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

            expectedElement.TriggerEvent("onerror", errorEventArgs);

            await cropperComponent.InvokeAsync(() =>
            {
                cropperComponent.Instance.IsReady(cropReadyEvent);
                cropperComponent.Instance.CropperIsCropped(cropEvent);
                cropperComponent.Instance.CropperIsEnded(cropEndEvent);
                cropperComponent.Instance.CropperIsMoved(cropMoveEvent);
                cropperComponent.Instance.CropperIsStarted(cropStartEvent);
                cropperComponent.Instance.CropperIsZoomed(zoomEvent);
            });
        }

        [Fact]
        public async Task Should_Render_CropperComponent_Without_Options_Parameter_SuccessfulAsync()
        {
            // arrange
            CancellationToken cancellationToken = new();
            ProgressEventArgs progressEventArgs = new Faker<ProgressEventArgs>()
                .Generate();

            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.OnLoadImageEvent, null);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent =
                _testContext.GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"img");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();
            Guid cropperComponentId = (Guid)cropperComponent.Instance
                .GetInstanceField("CropperComponentId");

            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            elementReference!.Value.Id.Should().NotBeNullOrEmpty();
            expectedElement.ClassName.Should().BeNullOrEmpty();
            expectedElement.GetAttribute("src").Should().BeNull();
            expectedElement.GetAttribute("blazor:elementreference").Should().Be(elementReference!.Value.Id);

            expectedElement.TriggerEvent("onload", progressEventArgs);
            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                cropperComponentId,
                elementReference!.Value,
                It.Is<Options>(o => VerifyOptions(o)),
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                cancellationToken), Times.Once());
        }

        [Fact]
        public void Should_Render_Custom_Input_Attributes()
        {
            // arrange
            bool clicked = false;
            bool changed = false;
            bool inputed = false;

            var customAttributes = new Dictionary<string, object>
            {
                { "id", "custom-input" },
                { "data-test", "123" },
                { "class", "custom-class" },
                { "onclick", EventCallback.Factory.Create(this, () => clicked = true) },
                { "onchange", EventCallback.Factory.Create(this, () => changed = true) },
                { "oninput", EventCallback.Factory.Create(this, () => inputed = true) }
            };

            // act
            var renderedComponent = _testContext.GetIRenderedComponent<CropperComponent>(parameters => parameters
                .Add(p => p.InputAttributes, customAttributes)
            );

            // assert
            var input = renderedComponent.Find("img");
            input.GetAttribute("id").Should().Be("custom-input");
            input.GetAttribute("data-test").Should().Be("123");
            input.GetAttribute("class").Should().Contain("custom-class");

            input.Click();
            input.Change(new ChangeEventArgs { Value = "new value" });
            input.Input(new ChangeEventArgs { Value = "typed value" });

            clicked.Should().BeTrue();
            changed.Should().BeTrue();
            inputed.Should().BeTrue();
        }

        [Fact]
        public async Task Should_Populate_ActiveEvents_For_Partial_Callback_Subscriptions_Without_Mutating_Options()
        {
            // arrange
            Options callerOptions = new();
            Options? capturedOptions = null;

            _mockCropperJsInterop
                .Setup(c => c.InitCropperAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<ElementReference>(),
                    It.IsAny<Options>(),
                    It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<Guid, ElementReference, Options, DotNetObjectReference<ICropperComponentBase>, CancellationToken>(
                    (_, _, opts, _, _) => capturedOptions = opts)
                .Returns(ValueTask.CompletedTask);

            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper(builder =>
            {
                builder
                    .Add(p => p.Options, callerOptions)
                    .Add(p => p.OnReadyEvent, _ => { })
                    .Add(p => p.OnCropEvent, _ => { });
            });

            // act
            await cropperComponent.Instance.InitCropperAsync();

            // assert
            callerOptions.ActiveEvents.Should().BeNull();
            capturedOptions.Should().NotBeNull();
            capturedOptions.Should().NotBeSameAs(callerOptions);
            capturedOptions!.ActiveEvents.Should().NotBeNull();
            capturedOptions.ActiveEvents!.Ready.Should().BeTrue();
            capturedOptions.ActiveEvents.CropStart.Should().BeFalse();
            capturedOptions.ActiveEvents.CropMove.Should().BeFalse();
            capturedOptions.ActiveEvents.CropEnd.Should().BeFalse();
            capturedOptions.ActiveEvents.Crop.Should().BeTrue();
            capturedOptions.ActiveEvents.Zoom.Should().BeFalse();
        }

        private bool VerifyOptions(Options options) =>
            options.DragMode == DragMode.Crop
            && options.InitialAspectRatio == null
            && options.AspectRatio == null
            && options.SetDataOptions == null
            && options.Preview == null
            && options.Modal == true
            && options.Guides == true
            && options.Center == true
            && options.Highlight == true
            && options.Background == true
            && options.AutoCrop == true
            && options.AutoCropArea == 0.5m
            && options.Movable == true
            && options.Rotatable == true
            && options.Scalable == true
            && options.Zoomable == false
            && options.ZoomOnTouch == true
            && options.ZoomOnWheel == true
            && options.WheelZoomRatio == 0.1m
            && options.CropBoxMovable == true
            && options.CropBoxResizable == true
            && options.MinCanvasWidth == 0
            && options.MinCanvasHeight == 0
            && options.MinCropBoxWidth == 0
            && options.MinCropBoxHeight == 0
            && options.CorrelationId == "Cropper.Blazor"
            && options.ActiveEvents != null
            && !options.ActiveEvents.Ready
            && !options.ActiveEvents.CropStart
            && !options.ActiveEvents.CropMove
            && !options.ActiveEvents.CropEnd
            && !options.ActiveEvents.Crop
            && !options.ActiveEvents.Zoom;
    }
}
