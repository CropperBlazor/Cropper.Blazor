using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Base;
using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperComponent_MultiSelectionDeclarative_Should : CropperComponentTestBase
    {
        [Fact]
        public async Task Collect_Multiple_CropperSelectionElement_With_Nested_Declarative_Children()
        {
            // arrange
            Options? capturedOptions = null;
            _mockCropperJsInterop
                .Setup(i => i.InitCropperAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<ElementReference>(),
                    It.IsAny<Options>(),
                    It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<Guid, ElementReference, Options, DotNetObjectReference<ICropperComponentBase>, CancellationToken>(
                    (_, _, options, _, _) => capturedOptions = options)
                .Returns(ValueTask.CompletedTask);

            IRenderedComponent<CropperComponent> cropper = RenderCropper(p => p
                .Add(c => c.Src, "photo.jpg")
                .Add(c => c.Options, new Options())
                .AddChildContent(builder =>
                {
                    builder.OpenComponent<CropperSelectionElement>(0);
                    builder.AddAttribute(1, nameof(CropperSelectionElement.X), 10m);
                    builder.AddAttribute(2, nameof(CropperSelectionElement.Y), 20m);
                    builder.AddAttribute(3, nameof(CropperSelectionElement.Width), 120m);
                    builder.AddAttribute(4, nameof(CropperSelectionElement.Height), 80m);
                    builder.AddAttribute(5, nameof(CropperSelectionElement.ChildContent), (RenderFragment)(child =>
                    {
                        child.OpenComponent<CropperGridElement>(0);
                        child.AddAttribute(1, nameof(CropperGridElement.Rows), 4m);
                        child.AddAttribute(2, nameof(CropperGridElement.Columns), 4m);
                        child.CloseComponent();

                        child.OpenComponent<CropperCrosshairElement>(3);
                        child.AddAttribute(4, nameof(CropperCrosshairElement.Centered), true);
                        child.CloseComponent();

                        child.OpenComponent<CropperHandleElement>(5);
                        child.AddAttribute(6, nameof(CropperHandleElement.Target), CropperHandleElementTarget.Move);
                        child.AddAttribute(7, nameof(CropperHandleElement.Action), CropperAction.Move);
                        child.CloseComponent();

                        child.OpenComponent<CropperResizeHandleElement>(8);
                        child.AddAttribute(9, nameof(CropperResizeHandleElement.ThemeColor), "#39f");
                        child.AddAttribute(10, nameof(CropperResizeHandleElement.Plain), true);
                        child.CloseComponent();
                    }));
                    builder.CloseComponent();

                    builder.OpenComponent<CropperSelectionElement>(6);
                    builder.AddAttribute(7, nameof(CropperSelectionElement.X), 150m);
                    builder.AddAttribute(8, nameof(CropperSelectionElement.Y), 40m);
                    builder.AddAttribute(9, nameof(CropperSelectionElement.Width), 100m);
                    builder.AddAttribute(10, nameof(CropperSelectionElement.Height), 100m);
                    builder.CloseComponent();
                }));

            // act
            await cropper.Instance.InitCropperAsync();

            // assert
            capturedOptions.Should().NotBeNull();
            capturedOptions!.SelectionsOptions.Should().NotBeNull();
            capturedOptions.SelectionsOptions!.Count.Should().Be(2);
            capturedOptions.SelectionOptions.Should().BeSameAs(capturedOptions.SelectionsOptions[0]);
            capturedOptions.SelectionsOptions[0].GridOptions!.Rows.Should().Be(4m);
            capturedOptions.SelectionsOptions[0].CrosshairOptions!.Centered.Should().BeTrue();
            capturedOptions.SelectionsOptions[0].MoveHandleOptions!.Action.Should().Be(CropperAction.Move);
            capturedOptions.SelectionsOptions[0].ResizeHandleOptions!.ThemeColor.Should().Be("#39f");
            capturedOptions.SelectionsOptions[0].ResizeHandleOptions!.Plain.Should().BeTrue();
            capturedOptions.SelectionsOptions[1].X.Should().Be(150m);

            // Re-render without nested children to exercise IDisposable cleanup on nested & top-level declarative elements
            cropper.ReRender(p => p
                .Add(c => c.Src, "photo.jpg")
                .AddChildContent(_ => { }));

            capturedOptions = null;
            await cropper.Instance.InitCropperAsync();
            capturedOptions.Should().NotBeNull();
            capturedOptions!.SelectionsOptions.Should().BeNull();
            capturedOptions.SelectionOptions.Should().BeNull();
        }

        [Fact]
        public async Task Cleanup_TopLevel_Declarative_Elements_When_Conditionally_Removed()
        {
            // arrange
            Options? capturedOptions = null;
            _mockCropperJsInterop
                .Setup(i => i.InitCropperAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<ElementReference>(),
                    It.IsAny<Options>(),
                    It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<Guid, ElementReference, Options, DotNetObjectReference<ICropperComponentBase>, CancellationToken>(
                    (_, _, options, _, _) => capturedOptions = options)
                .Returns(ValueTask.CompletedTask);

            IRenderedComponent<CropperComponent> cropper = RenderCropper(p => p
                .Add(c => c.Src, "photo.jpg")
                .Add(c => c.Options, new Options())
                .AddChildContent(builder =>
                {
                    builder.OpenComponent<CropperCanvasElement>(0);
                    builder.AddAttribute(1, nameof(CropperCanvasElement.Background), true);
                    builder.CloseComponent();

                    builder.OpenComponent<CropperImageElement>(2);
                    builder.AddAttribute(3, nameof(CropperImageElement.Rotatable), true);
                    builder.CloseComponent();

                    builder.OpenComponent<CropperShadeElement>(4);
                    builder.AddAttribute(5, nameof(CropperShadeElement.BorderRadius), "8px");
                    builder.CloseComponent();

                    builder.OpenComponent<CropperGridElement>(6);
                    builder.AddAttribute(7, nameof(CropperGridElement.Rows), 3m);
                    builder.CloseComponent();

                    builder.OpenComponent<CropperCrosshairElement>(8);
                    builder.AddAttribute(9, nameof(CropperCrosshairElement.Centered), true);
                    builder.CloseComponent();

                    builder.OpenComponent<CropperHandleElement>(10);
                    builder.AddAttribute(11, nameof(CropperHandleElement.Target), CropperHandleElementTarget.Plain);
                    builder.CloseComponent();

                    builder.OpenComponent<CropperHandleElement>(12);
                    builder.AddAttribute(13, nameof(CropperHandleElement.Target), CropperHandleElementTarget.Move);
                    builder.CloseComponent();

                    builder.OpenComponent<CropperResizeHandleElement>(14);
                    builder.AddAttribute(15, nameof(CropperResizeHandleElement.ThemeColor), "#123");
                    builder.CloseComponent();
                }));

            // act: remove all declarative children
            cropper.ReRender(p => p
                .Add(c => c.Src, "photo.jpg")
                .AddChildContent(_ => { }));

            await cropper.Instance.InitCropperAsync();

            // assert
            capturedOptions.Should().NotBeNull();
            capturedOptions!.CanvasOptions.Should().BeNull();
            capturedOptions.ImageOptions.Should().BeNull();
            capturedOptions.ShadeOptions.Should().BeNull();
            capturedOptions.GridOptions.Should().BeNull();
            capturedOptions.CrosshairOptions.Should().BeNull();
            capturedOptions.HandleOptions.Should().BeNull();
            capturedOptions.MoveHandleOptions.Should().BeNull();
            capturedOptions.ResizeHandleOptions.Should().BeNull();
        }

        [Fact]
        public void Clone_Options_Should_Copy_SelectionsOptions_List()
        {
            // arrange
            Options original = new()
            {
                SelectionsOptions = new List<SelectionElementOptions>
                {
                    new() { X = 10m, Y = 20m, Width = 100m, Height = 80m }
                }
            };

            // act
            Options cloned = original.Clone();
            cloned.SelectionsOptions!.Add(new SelectionElementOptions { X = 50m });

            // assert
            cloned.SelectionsOptions.Should().HaveCount(2);
            original.SelectionsOptions.Should().HaveCount(1);
        }

        [Fact]
        public async Task InitCropperAsync_Should_Return_Immediately_After_DisposeAsync()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropper = RenderCropper(p => p.Add(c => c.Src, "photo.jpg"));
            await cropper.Instance.DisposeAsync();

            // act
            await cropper.Instance.InitCropperAsync();

            // assert
            _mockCropperJsInterop.Verify(
                i => i.InitCropperAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<ElementReference>(),
                    It.IsAny<Options>(),
                    It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()),
                Times.Never());
        }

        [Fact]
        public void Cover_DeclarativeElement_Base_And_Standalone_Edge_Cases()
        {
            // arrange & act
            using MinimalDeclarativeElement minimal = new();
            minimal.Dispose();

            using CropperSelectionElement uninitializedSelection = new();
            uninitializedSelection.SetGridElementOptions(new GridElementOptions { Rows = 2m });
            uninitializedSelection.Dispose();

            IRenderedComponent<CropperSelectionElement> orphanSelectionWithoutChildren =
                _testContext.GetIRenderedComponent<CropperSelectionElement>(p => p.Add(s => s.X, 1m));
            orphanSelectionWithoutChildren.ReRender(p => p.Add(s => s.X, 2m));
            orphanSelectionWithoutChildren.Instance.Dispose();

            IRenderedComponent<CropperSelectionElement> orphanSelectionWithChildren =
                _testContext.GetIRenderedComponent<CropperSelectionElement>(p => p
                    .Add(s => s.X, 3m)
                    .AddChildContent<CropperGridElement>(g => g.Add(x => x.Rows, 2m)));
            orphanSelectionWithChildren.ReRender(p => p
                .Add(s => s.X, 4m)
                .AddChildContent<CropperGridElement>(g => g.Add(x => x.Rows, 3m)));
            orphanSelectionWithChildren.Instance.Dispose();

            IRenderedComponent<CropperCanvasElement> orphanCanvas = _testContext.GetIRenderedComponent<CropperCanvasElement>();
            orphanCanvas.Instance.Dispose();

            IRenderedComponent<CropperImageElement> orphanImage = _testContext.GetIRenderedComponent<CropperImageElement>();
            orphanImage.Instance.Dispose();

            IRenderedComponent<CropperShadeElement> orphanShade = _testContext.GetIRenderedComponent<CropperShadeElement>();
            orphanShade.Instance.Dispose();

            IRenderedComponent<CropperGridElement> orphanGrid = _testContext.GetIRenderedComponent<CropperGridElement>();
            orphanGrid.Instance.Dispose();

            IRenderedComponent<CropperCrosshairElement> orphanCrosshair = _testContext.GetIRenderedComponent<CropperCrosshairElement>();
            orphanCrosshair.Instance.Dispose();

            IRenderedComponent<CropperHandleElement> orphanPlainHandle = _testContext.GetIRenderedComponent<CropperHandleElement>(
                p => p.Add(h => h.Target, CropperHandleElementTarget.Plain));
            orphanPlainHandle.Instance.Dispose();

            IRenderedComponent<CropperHandleElement> orphanMoveHandle = _testContext.GetIRenderedComponent<CropperHandleElement>(
                p => p.Add(h => h.Target, CropperHandleElementTarget.Move));
            orphanMoveHandle.Instance.Dispose();

            IRenderedComponent<CropperResizeHandleElement> orphanResizeHandle = _testContext.GetIRenderedComponent<CropperResizeHandleElement>();
            orphanResizeHandle.Instance.Dispose();

            // assert
            orphanSelectionWithChildren.Instance.Should().NotBeNull();
        }

        [Fact]
        public async Task Should_Coexist_Declarative_SelectionElement_With_Imperative_Commands_And_Template()
        {
            // arrange
            const string customTemplate = "<cropper-canvas><cropper-image></cropper-image><cropper-selection></cropper-selection></cropper-canvas>";
            Options? capturedOptions = null;

            _mockCropperJsInterop
                .Setup(i => i.InitCropperAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<ElementReference>(),
                    It.IsAny<Options>(),
                    It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<Guid, ElementReference, Options, DotNetObjectReference<ICropperComponentBase>, CancellationToken>(
                    (_, _, options, _, _) => capturedOptions = options)
                .Returns(ValueTask.CompletedTask);

            IRenderedComponent<CropperComponent> cropper = RenderCropper(p => p
                .Add(c => c.Src, "photo.jpg")
                .Add(c => c.Options, new Options { Template = customTemplate })
                .AddChildContent(builder =>
                {
                    builder.OpenComponent<CropperSelectionElement>(0);
                    builder.AddAttribute(1, nameof(CropperSelectionElement.X), 10m);
                    builder.AddAttribute(2, nameof(CropperSelectionElement.Y), 20m);
                    builder.AddAttribute(3, nameof(CropperSelectionElement.Width), 120m);
                    builder.AddAttribute(4, nameof(CropperSelectionElement.Height), 80m);
                    builder.AddAttribute(5, nameof(CropperSelectionElement.Multiple), true);
                    builder.CloseComponent();
                }));
            Guid cropperId = GetCropperId(cropper);

            // act
            await cropper.Instance.InitCropperAsync();
            await cropper.Instance.CreateSelectionAsync(200m, 50m, 90m, 90m);
            await cropper.Instance.RemoveSelectionByIndexAsync(1);
            await cropper.Instance.ReplaceAsync("photo-2.jpg");

            // assert
            capturedOptions.Should().NotBeNull();
            capturedOptions!.Template.Should().Be(customTemplate);
            capturedOptions.SelectionOptions.Should().NotBeNull();
            capturedOptions.SelectionOptions!.X.Should().Be(10m);
            capturedOptions.SelectionOptions.Multiple.Should().BeTrue();
            cropper.Find("img").GetAttribute("src").Should().Be("photo.jpg");

            _mockCropperJsInterop.Verify(
                i => i.CreateSelectionAsync(cropperId, 200m, 50m, 90m, 90m, It.IsAny<CancellationToken>()),
                Times.Once());
            _mockCropperJsInterop.Verify(
                i => i.RemoveSelectionByIndexAsync(cropperId, 1, It.IsAny<CancellationToken>()),
                Times.Once());
            _mockCropperJsInterop.Verify(
                i => i.ReplaceAsync(cropperId, "photo-2.jpg", It.IsAny<CancellationToken>()),
                Times.Once());
        }

        private sealed class MinimalDeclarativeElement : CropperDeclarativeElementBase
        {
        }
    }
}
