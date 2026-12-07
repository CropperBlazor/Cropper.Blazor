using System;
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

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperViewer_Should : BunitTestBase
    {
        private readonly Mock<ICropperJsInterop> _mockCropperJsInterop;

        public CropperViewer_Should()
        {
            _mockCropperJsInterop = new Mock<ICropperJsInterop>();
            _testContext.Services.AddSingleton(_mockCropperJsInterop.Object);
        }

        [Fact]
        public async Task Should_Unsubscribe_From_Previous_CropperState_When_Changed_Or_Cleared()
        {
            // arrange
            CropperState firstState = new();
            CropperState secondState = new();

            IRenderedComponent<CropperComponent> firstCropper = _testContext.GetIRenderedComponent<CropperComponent>();
            IRenderedComponent<CropperComponent> secondCropper = _testContext.GetIRenderedComponent<CropperComponent>();

            IRenderedComponent<CropperViewer> viewer = _testContext.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.CropperState, firstState));

            await firstState.NotifyCropperInitializedAsync(firstCropper.Instance);

            // act: switch to second state, then notify first state again (must not invoke viewer)
            UpdateViewerParameters(viewer, parameters => parameters
                .Add(p => p.CropperState, secondState));

            await firstState.NotifyCropperInitializedAsync(firstCropper.Instance);
            await secondState.NotifyCropperInitializedAsync(secondCropper.Instance);

            // act: clear state to null, then notify second state again (must not invoke viewer)
            UpdateViewerParameters(viewer, parameters => parameters
                .Add(p => p.CropperState, null));

            await secondState.NotifyCropperInitializedAsync(secondCropper.Instance);

            // assert
            _mockCropperJsInterop.Verify(
                c => c.InitializeViewerAsync(
                    firstCropper.Instance.CropperComponentId,
                    It.IsAny<ElementReference>(),
                    It.IsAny<CancellationToken>(),
                    null),
                Times.Once());
            _mockCropperJsInterop.Verify(
                c => c.InitializeViewerAsync(
                    secondCropper.Instance.CropperComponentId,
                    It.IsAny<ElementReference>(),
                    It.IsAny<CancellationToken>(),
                    null),
                Times.Once());
        }

        [Fact]
        public async Task Should_Pass_ViewerElementOptions_When_Bound_With_Attributes()
        {
            // arrange
            CropperState state = new();
            IRenderedComponent<CropperComponent> cropper = _testContext.GetIRenderedComponent<CropperComponent>();

            IRenderedComponent<CropperViewer> viewer = _testContext.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.CropperState, state)
                .Add(p => p.SelectionIndex, 1)
                .Add(p => p.Resize, CropperViewerResize.Both)
                .Add(p => p.Slottable, true)
                .Add(p => p.ThemeColor, "#39f")
                .Add(p => p.Hidden, true)
                .Add(p => p.ShadowRootMode, "open"));

            // act
            await state.NotifyCropperInitializedAsync(cropper.Instance);

            // assert
            _mockCropperJsInterop.Verify(
                c => c.InitializeViewerAsync(
                    cropper.Instance.CropperComponentId,
                    It.IsAny<ElementReference>(),
                    It.Is<ViewerElementOptions>(o =>
                        o.Resize == CropperViewerResize.Both
                        && o.Slottable == true
                        && o.ThemeColor == "#39f"
                        && o.Hidden == true
                        && o.ShadowRootMode == "open"),
                    It.IsAny<CancellationToken>(),
                    1),
                Times.Once());
            await viewer.Instance.DisposeAsync();
        }

        [Fact]
        public void Should_Render_Standalone_CropperViewer_And_Load_Module()
        {
            // act
            IRenderedComponent<CropperViewer> viewer = _testContext.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.Class, "preview-box")
                .Add(p => p.Selection, "#main-selection")
                .Add(p => p.Resize, CropperViewerResize.Horizontal)
                .Add(p => p.Slottable, false)
                .Add(p => p.ThemeColor, "#ff0000")
                .Add(p => p.Hidden, true)
                .Add(p => p.ShadowRootMode, "open"));

            // assert
            viewer.MarkupMatches(
                "<cropper-viewer class=\"preview-box\" selection=\"#main-selection\" resize=\"horizontal\" slottable=\"false\" theme-color=\"#ff0000\" hidden shadow-root-mode=\"open\"></cropper-viewer>");
            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(It.IsAny<CancellationToken>()), Times.Once());
        }

        [Fact]
        public async Task Should_Ignore_Teardown_Exceptions_In_Initialize_Standalone_And_DisposeAsync()
        {
            // arrange
            _mockCropperJsInterop
                .SetupSequence(c => c.InitializeViewerAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<ElementReference>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>()))
                .ThrowsAsync(new JSDisconnectedException("Disconnected"))
                .ThrowsAsync(new TaskCanceledException("Canceled"))
                .ThrowsAsync(new ObjectDisposedException("Viewer"));

            _mockCropperJsInterop
                .SetupSequence(c => c.TryLoadModuleAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask)
                .ThrowsAsync(new JSDisconnectedException("Disconnected"))
                .ThrowsAsync(new TaskCanceledException("Canceled"))
                .ThrowsAsync(new ObjectDisposedException("Viewer"));

            CropperState state = new();
            IRenderedComponent<CropperComponent> cropper = _testContext.GetIRenderedComponent<CropperComponent>();
            IRenderedComponent<CropperViewer> boundViewer = _testContext.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.CropperState, state));

            // act & assert
            Func<Task> actDisconnected = async () => await state.NotifyCropperInitializedAsync(cropper.Instance);
            Func<Task> actCanceled = async () => await state.NotifyCropperInitializedAsync(cropper.Instance);
            Func<Task> actDisposed = async () => await state.NotifyCropperInitializedAsync(cropper.Instance);
            Func<Task> actDispose = async () => await boundViewer.Instance.DisposeAsync();

            await actDisconnected.Should().NotThrowAsync();
            await actCanceled.Should().NotThrowAsync();
            await actDisposed.Should().NotThrowAsync();
            await actDispose.Should().NotThrowAsync();

            Action actStandalone1 = () => _testContext.GetIRenderedComponent<CropperViewer>(p => p.Add(v => v.Selection, "#s1"));
            Action actStandalone2 = () => _testContext.GetIRenderedComponent<CropperViewer>(p => p.Add(v => v.Selection, "#s2"));
            Action actStandalone3 = () => _testContext.GetIRenderedComponent<CropperViewer>(p => p.Add(v => v.Selection, "#s3"));

            actStandalone1.Should().NotThrow();
            actStandalone2.Should().NotThrow();
            actStandalone3.Should().NotThrow();
        }

        private static void UpdateViewerParameters(
            IRenderedComponent<CropperViewer> viewer,
            Action<ComponentParameterCollectionBuilder<CropperViewer>> parameterBuilder)
        {
#if NET8_0_OR_GREATER
            viewer.Render(parameterBuilder);
#else
            viewer.SetParametersAndRender(parameterBuilder);
#endif
        }
    }
}
