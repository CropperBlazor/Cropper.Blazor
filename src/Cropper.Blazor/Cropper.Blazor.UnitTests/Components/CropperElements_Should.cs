using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
using Cropper.Blazor.Services;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;
using Xunit;

#if NET8_0_OR_GREATER
using TestContext = Bunit.BunitContext;
#endif

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperElements_Should : IDisposable
    {
        private readonly TestContext _testContext;

        public CropperElements_Should()
        {
            _testContext = new TestContext();
        }

        [Fact]
        public void Render_CropperCanvas_With_Class_And_Attributes()
        {
            AssertCustomElement<CropperCanvas>("cropper-canvas");
        }

        [Fact]
        public void Render_CropperImage_With_Class_And_Attributes()
        {
            AssertCustomElement<CropperImage>("cropper-image");
        }

        [Fact]
        public void Render_CropperSelection_With_Class_And_Attributes()
        {
            AssertCustomElement<CropperSelection>("cropper-selection");
        }

        [Fact]
        public void Render_CropperShade_With_Class_And_Attributes()
        {
            AssertCustomElement<CropperShade>("cropper-shade");
        }

        [Fact]
        public void Render_CropperHandle_With_Class_And_Attributes()
        {
            AssertCustomElement<CropperHandle>("cropper-handle");
        }

        [Fact]
        public void Render_CropperGrid_With_Class_And_Attributes()
        {
            AssertCustomElement<CropperGrid>("cropper-grid");
        }

        [Fact]
        public void Render_CropperCrosshair_With_Class_And_Attributes()
        {
            AssertCustomElement<CropperCrosshair>("cropper-crosshair");
        }

        [Fact]
        public void Render_Nested_Cropper_Elements()
        {
            // act
            IRenderedComponent<CropperCanvas> component = _testContext.GetIRenderedComponent<CropperCanvas>(parameters => parameters
                .AddChildContent<CropperSelection>(selectionParameters => selectionParameters
                    .AddChildContent<CropperGrid>()));

            // assert
            component.MarkupMatches("<cropper-canvas><cropper-selection><cropper-grid></cropper-grid></cropper-selection></cropper-canvas>");
        }

        [Fact]
        public void AutoLoad_Module_And_Expose_ElementReference_On_Standalone_Elements()
        {
            // arrange
            TestContext contextWithDi = new();

            try
            {
                Mock<ICropperJsInterop> mockInterop = new();
                contextWithDi.Services.AddSingleton(mockInterop.Object);

                // act
                IRenderedComponent<CropperCanvas> canvas = contextWithDi.GetIRenderedComponent<CropperCanvas>(p => p
                    .Add(c => c.Background, true)
                    .Add(c => c.Disabled, false)
                    .Add(c => c.ScaleStep, 0.25m)
                    .Add(c => c.Slottable, false)
                    .Add(c => c.ThemeColor, "#39f")
                    .Add(c => c.ShadowRootMode, "open")
                    .Add(c => c.Hidden, true));

                // assert
                canvas.MarkupMatches(
                    "<cropper-canvas hidden shadow-root-mode=\"open\" slottable=\"false\" theme-color=\"#39f\" background disabled=\"false\" scale-step=\"0.25\"></cropper-canvas>");
                canvas.Instance.ElementReference.Id.Should().NotBeNullOrEmpty();
                mockInterop.Verify(c => c.TryLoadModuleAsync(It.IsAny<CancellationToken>()), Times.Once());
            }
            finally
            {
                contextWithDi.DisposeTestContext();
            }
        }

        [Fact]
        public void Render_Strongly_Typed_Attributes_For_All_Cropper_V2_Elements()
        {
            // act
            IRenderedComponent<CropperImage> image = _testContext.GetIRenderedComponent<CropperImage>(p => p
                .Add(i => i.Src, "photo.jpg")
                .Add(i => i.Alt, "Photo")
                .Add(i => i.CrossOrigin, "anonymous")
                .Add(i => i.Decoding, "async")
                .Add(i => i.ElementTiming, "hero")
                .Add(i => i.FetchPriority, "high")
                .Add(i => i.Loading, "lazy")
                .Add(i => i.ReferrerPolicy, "no-referrer")
                .Add(i => i.Sizes, "100vw")
                .Add(i => i.SrcSet, "a.jpg 1x, b.jpg 2x")
                .Add(i => i.InitialFit, CropperImageFit.Cover)
                .Add(i => i.MaxFit, CropperImageFit.Fill)
                .Add(i => i.MinFit, CropperImageFit.ScaleDown)
                .Add(i => i.MaxInset, "20px")
                .Add(i => i.MinInset, "0")
                .Add(i => i.Rotatable, true)
                .Add(i => i.Scalable, true)
                .Add(i => i.Skewable, false)
                .Add(i => i.Translatable, true)
                .Add(i => i.ZoomAroundCenter, true));

            IRenderedComponent<CropperShade> shade = _testContext.GetIRenderedComponent<CropperShade>(p => p
                .Add(s => s.X, 10m)
                .Add(s => s.Y, 20m)
                .Add(s => s.Width, 100m)
                .Add(s => s.Height, 80m)
                .Add(s => s.BorderRadius, "50%"));

            IRenderedComponent<CropperHandle> handle = _testContext.GetIRenderedComponent<CropperHandle>(p => p
                .Add(h => h.Action, CropperAction.ResizeNorthEast)
                .Add(h => h.Plain, true));

            IRenderedComponent<CropperSelection> selection = _testContext.GetIRenderedComponent<CropperSelection>(p => p
                .Add(s => s.Active, true)
                .Add(s => s.AspectRatio, 1.5m)
                .Add(s => s.BorderRadius, "12px")
                .Add(s => s.Dynamic, true)
                .Add(s => s.Height, 120m)
                .Add(s => s.InitialAspectRatio, 1.5m)
                .Add(s => s.InitialCoverage, 0.8m)
                .Add(s => s.Keyboard, true)
                .Add(s => s.Linked, true)
                .Add(s => s.MaxInset, "10%")
                .Add(s => s.MinInset, "4px")
                .Add(s => s.Movable, true)
                .Add(s => s.Multiple, true)
                .Add(s => s.Outlined, true)
                .Add(s => s.Precise, true)
                .Add(s => s.Resizable, true)
                .Add(s => s.ResizeAroundCenter, true)
                .Add(s => s.Width, 180m)
                .Add(s => s.X, 5m)
                .Add(s => s.Y, 15m)
                .Add(s => s.ZoomAroundCenter, true)
                .Add(s => s.Zoomable, true));

            IRenderedComponent<CropperGrid> grid = _testContext.GetIRenderedComponent<CropperGrid>(p => p
                .Add(g => g.Bordered, true)
                .Add(g => g.Columns, 4m)
                .Add(g => g.Covered, true)
                .Add(g => g.Rows, 3m));

            IRenderedComponent<CropperCrosshair> crosshair = _testContext.GetIRenderedComponent<CropperCrosshair>(p => p
                .Add(c => c.Centered, true));

            // assert
            image.MarkupMatches(
                "<cropper-image src=\"photo.jpg\" alt=\"Photo\" crossorigin=\"anonymous\" decoding=\"async\" elementtiming=\"hero\" fetchpriority=\"high\" loading=\"lazy\" referrerpolicy=\"no-referrer\" sizes=\"100vw\" srcset=\"a.jpg 1x, b.jpg 2x\" initial-fit=\"cover\" max-fit=\"fill\" max-inset=\"20px\" min-fit=\"scale-down\" min-inset=\"0\" rotatable scalable skewable=\"false\" translatable zoom-around-center></cropper-image>");
            shade.MarkupMatches(
                "<cropper-shade x=\"10\" y=\"20\" width=\"100\" height=\"80\" border-radius=\"50%\"></cropper-shade>");
            handle.MarkupMatches(
                "<cropper-handle action=\"ne-resize\" plain></cropper-handle>");
            selection.MarkupMatches(
                "<cropper-selection active aspect-ratio=\"1.5\" border-radius=\"12px\" dynamic height=\"120\" initial-aspect-ratio=\"1.5\" initial-coverage=\"0.8\" keyboard linked max-inset=\"10%\" min-inset=\"4px\" movable multiple outlined precise resizable resize-around-center width=\"180\" x=\"5\" y=\"15\" zoom-around-center zoomable></cropper-selection>");
            grid.MarkupMatches(
                "<cropper-grid bordered columns=\"4\" covered rows=\"3\"></cropper-grid>");
            crosshair.MarkupMatches(
                "<cropper-crosshair centered></cropper-crosshair>");
        }

        [Fact]
        public void Ignore_Teardown_Exceptions_During_AutoLoad()
        {
            // arrange
            TestContext contextWithDi = new();

            try
            {
                Mock<ICropperJsInterop> mockInterop = new();
                mockInterop
                    .SetupSequence(c => c.TryLoadModuleAsync(It.IsAny<CancellationToken>()))
                    .ThrowsAsync(new JSDisconnectedException("Disconnected"))
                    .ThrowsAsync(new TaskCanceledException("Canceled"))
                    .ThrowsAsync(new ObjectDisposedException("Interop"));
                contextWithDi.Services.AddSingleton(mockInterop.Object);

                // act & assert
                Action act1 = () => contextWithDi.GetIRenderedComponent<CropperCanvas>();
                Action act2 = () => contextWithDi.GetIRenderedComponent<CropperCanvas>();
                Action act3 = () => contextWithDi.GetIRenderedComponent<CropperCanvas>();

                act1.Should().NotThrow();
                act2.Should().NotThrow();
                act3.Should().NotThrow();
            }
            finally
            {
                contextWithDi.DisposeTestContext();
            }
        }

        [Fact]
        public void Merge_InputAttributes_And_AdditionalAttributes_With_InputAttributes_Precedence()
        {
            // arrange
            Dictionary<string, object> inputAttributes = new()
            {
                { "data-shared", "from-input" },
                { "data-input-only", "input-val" }
            };

            // act
            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>(p => p
                .Add(c => c.InputAttributes, inputAttributes)
                .AddUnmatched("data-shared", "from-additional")
                .AddUnmatched("data-additional-only", "additional-val"));

            // assert
            canvas.MarkupMatches(
                "<cropper-canvas data-shared=\"from-input\" data-additional-only=\"additional-val\" data-input-only=\"input-val\"></cropper-canvas>");
        }

        [Fact]
        public void Reset_Nullable_Numeric_Attributes_Emits_CropperJs_Defaults_On_Canvas_And_Grid()
        {
            // arrange & act: initial render omits unset numeric attributes
            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>();
            IRenderedComponent<CropperGrid> grid = _testContext.GetIRenderedComponent<CropperGrid>();

            // assert: clean initial markup
            canvas.MarkupMatches("<cropper-canvas></cropper-canvas>");
            grid.MarkupMatches("<cropper-grid></cropper-grid>");

            // act: set explicit numeric values, then clear back to null
            canvas.ReRender(p => p.Add(c => c.ScaleStep, 0.25m));
            canvas.MarkupMatches("<cropper-canvas scale-step=\"0.25\"></cropper-canvas>");
            canvas.ReRender(p => p.Add(c => c.ScaleStep, (decimal?)null));

            grid.ReRender(p => p.Add(g => g.Columns, 5m).Add(g => g.Rows, 4m));
            grid.MarkupMatches("<cropper-grid columns=\"5\" rows=\"4\"></cropper-grid>");
            grid.ReRender(p => p.Add(g => g.Columns, (decimal?)null).Add(g => g.Rows, (decimal?)null));

            // assert: clearing emits Cropper.js defaults instead of removing attributes (which coerces Number(null) -> 0)
            canvas.MarkupMatches("<cropper-canvas scale-step=\"0.1\"></cropper-canvas>");
            grid.MarkupMatches("<cropper-grid columns=\"3\" rows=\"3\"></cropper-grid>");
        }

        [Fact]
        public void Reset_Nullable_Enum_Attributes_Emits_CropperJs_Defaults_On_Image_And_Viewer()
        {
            // arrange & act: initial render omits unset enum attributes
            IRenderedComponent<CropperImage> image = _testContext.GetIRenderedComponent<CropperImage>();
            IRenderedComponent<CropperViewer> viewer = _testContext.GetIRenderedComponent<CropperViewer>(p => p
                .Add(v => v.Selection, "#main-selection"));

            // assert: clean initial markup
            image.MarkupMatches("<cropper-image></cropper-image>");
            viewer.MarkupMatches("<cropper-viewer selection=\"#main-selection\"></cropper-viewer>");

            // act: set explicit enum values, then clear back to null
            image.ReRender(p => p.Add(i => i.InitialFit, CropperImageFit.Cover));
            image.MarkupMatches("<cropper-image initial-fit=\"cover\"></cropper-image>");
            image.ReRender(p => p.Add(i => i.InitialFit, (CropperImageFit?)null));

            viewer.ReRender(p => p.Add(v => v.Resize, CropperViewerResize.Horizontal));
            viewer.MarkupMatches("<cropper-viewer selection=\"#main-selection\" resize=\"horizontal\"></cropper-viewer>");
            viewer.ReRender(p => p.Add(v => v.Resize, (CropperViewerResize?)null));

            // assert: clearing emits Cropper.js defaults instead of removing attributes (which sets property to null)
            image.MarkupMatches("<cropper-image initial-fit=\"contain\"></cropper-image>");
            viewer.MarkupMatches("<cropper-viewer selection=\"#main-selection\" resize=\"vertical\"></cropper-viewer>");
        }

        [Fact]
        public void Reset_Nullable_Inset_Attributes_Emits_Auto_On_Image_And_Selection()
        {
            // arrange & act: initial render omits unset inset attributes
            IRenderedComponent<CropperImage> image = _testContext.GetIRenderedComponent<CropperImage>();
            IRenderedComponent<CropperSelection> selection = _testContext.GetIRenderedComponent<CropperSelection>();

            image.MarkupMatches("<cropper-image></cropper-image>");
            selection.MarkupMatches("<cropper-selection></cropper-selection>");

            // act: set explicit inset values, then clear back to null
            image.ReRender(p => p.Add(i => i.MinInset, "0").Add(i => i.MaxInset, "20px"));
            image.MarkupMatches("<cropper-image max-inset=\"20px\" min-inset=\"0\"></cropper-image>");
            image.ReRender(p => p.Add(i => i.MinInset, (string?)null).Add(i => i.MaxInset, (string?)null));

            selection.ReRender(p => p.Add(s => s.MinInset, "4px").Add(s => s.MaxInset, "10%"));
            selection.MarkupMatches("<cropper-selection max-inset=\"10%\" min-inset=\"4px\"></cropper-selection>");
            selection.ReRender(p => p.Add(s => s.MinInset, (string?)null).Add(s => s.MaxInset, (string?)null));

            // assert: clearing emits "auto" instead of removing attributes (which assigns null in JS)
            image.MarkupMatches("<cropper-image max-inset=\"auto\" min-inset=\"auto\"></cropper-image>");
            selection.MarkupMatches("<cropper-selection max-inset=\"auto\" min-inset=\"auto\"></cropper-selection>");
        }

        [Fact]
        public void Render_DefaultHandles_Inside_CropperSelection_When_Enabled()
        {
            // act
            IRenderedComponent<CropperSelection> selectionWithHandles = _testContext.GetIRenderedComponent<CropperSelection>(p => p
                .Add(s => s.DefaultHandles, true)
                .Add(s => s.ChildContent, builder =>
                {
                    builder.OpenComponent<CropperGrid>(0);
                    builder.CloseComponent();
                }));

            // assert
            selectionWithHandles.MarkupMatches(
                "<cropper-selection>" +
                "<cropper-handle action=\"move\"></cropper-handle>" +
                "<cropper-handle action=\"n-resize\"></cropper-handle>" +
                "<cropper-handle action=\"e-resize\"></cropper-handle>" +
                "<cropper-handle action=\"s-resize\"></cropper-handle>" +
                "<cropper-handle action=\"w-resize\"></cropper-handle>" +
                "<cropper-handle action=\"ne-resize\"></cropper-handle>" +
                "<cropper-handle action=\"nw-resize\"></cropper-handle>" +
                "<cropper-handle action=\"se-resize\"></cropper-handle>" +
                "<cropper-handle action=\"sw-resize\"></cropper-handle>" +
                "<cropper-grid></cropper-grid>" +
                "</cropper-selection>");
        }

        public void Dispose()
        {
            _testContext.DisposeTestContext();
            GC.SuppressFinalize(this);
        }

        private void AssertCustomElement<TComponent>(string elementName)
            where TComponent : CropperElementBase, IComponent
        {
            // arrange
            const string expectedClass = "cropper-element";

            // act
            IRenderedComponent<TComponent> component = _testContext.GetIRenderedComponent<TComponent>(parameters => parameters
                .Add(p => p.Class, expectedClass)
                .AddUnmatched("data-testid", elementName)
                .AddUnmatched("movable", true));

            // assert
            component.MarkupMatches($"<{elementName} class=\"{expectedClass}\" data-testid=\"{elementName}\" movable></{elementName}>");
        }
    }
}
