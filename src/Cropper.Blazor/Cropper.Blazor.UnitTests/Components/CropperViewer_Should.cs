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
            viewer.ReRender(parameters => parameters
                .Add(p => p.CropperState, secondState));

            await firstState.NotifyCropperInitializedAsync(firstCropper.Instance);
            await secondState.NotifyCropperInitializedAsync(secondCropper.Instance);

            // act: clear state to null, then notify second state again (must not invoke viewer)
            viewer.ReRender(parameters => parameters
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
        public void Should_Render_Standalone_CropperViewer_And_Sync_On_Selection_Or_Resize_Changes()
        {
            // arrange: first attempt returns false (target selection not yet mounted), then true on subsequent syncs
            _mockCropperJsInterop
                .SetupSequence(c => c.SyncStandaloneViewerAsync(
                    It.IsAny<ElementReference>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false)
                .ReturnsAsync(true)
                .ReturnsAsync(true)
                .ReturnsAsync(true)
                .ReturnsAsync(true);

            // act
            IRenderedComponent<CropperViewer> viewer = _testContext.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.Class, "preview-box")
                .Add(p => p.Selection, "#main-selection")
                .Add(p => p.Resize, CropperViewerResize.Horizontal)
                .Add(p => p.Slottable, false)
                .Add(p => p.ThemeColor, "#ff0000")
                .Add(p => p.Hidden, true)
                .Add(p => p.ShadowRootMode, "open"));

            // Previous sync returned false -> next render retries and succeeds
            viewer.ReRender(parameters => parameters.Add(p => p.Class, "preview-box-retry"));

            // Now synced -> unrelated attribute change must NOT trigger redundant sync
            viewer.ReRender(parameters => parameters.Add(p => p.Class, "preview-box-updated"));

            // Changed Selection -> must sync again
            viewer.ReRender(parameters => parameters.Add(p => p.Selection, "#secondary-selection"));

            // Changed Resize -> must sync again
            viewer.ReRender(parameters => parameters.Add(p => p.Resize, CropperViewerResize.Vertical));

            // Switch to bound mode and back to standalone -> must reset sync flag and re-sync
            viewer.ReRender(parameters => parameters.Add(p => p.CropperState, new CropperState()));
            viewer.ReRender(parameters => parameters.Add(p => p.CropperState, null));

            // assert
            viewer.MarkupMatches(
                "<cropper-viewer class=\"preview-box-updated\" selection=\"#secondary-selection\" resize=\"vertical\" slottable=\"false\" theme-color=\"#ff0000\" hidden shadow-root-mode=\"open\"></cropper-viewer>");
            _mockCropperJsInterop.Verify(
                c => c.SyncStandaloneViewerAsync(It.IsAny<ElementReference>(), It.IsAny<CancellationToken>()),
                Times.Exactly(5));
        }

        [Fact]
        public void Should_Render_Nested_Standalone_CropperViewer_Without_Selection_Or_CropperState()
        {
            // arrange
            _mockCropperJsInterop
                .Setup(c => c.SyncStandaloneViewerAsync(
                    It.IsAny<ElementReference>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // act
            IRenderedComponent<CropperViewer> viewer = _testContext.GetIRenderedComponent<CropperViewer>();

            // assert
            viewer.MarkupMatches("<cropper-viewer></cropper-viewer>");
            _mockCropperJsInterop.Verify(
                c => c.SyncStandaloneViewerAsync(It.IsAny<ElementReference>(), It.IsAny<CancellationToken>()),
                Times.Once());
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
                .SetupSequence(c => c.SyncStandaloneViewerAsync(
                    It.IsAny<ElementReference>(),
                    It.IsAny<CancellationToken>()))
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

        [Fact]
        public async Task Should_Initialize_In_OnAfterRenderAsync_When_CropperState_Already_Initialized_And_Skip_Duplicate_Notify()
        {
            // arrange
            CropperState state = new();
            IRenderedComponent<CropperComponent> cropper = _testContext.GetIRenderedComponent<CropperComponent>();
            await state.NotifyCropperInitializedAsync(cropper.Instance);

            // act
            IRenderedComponent<CropperViewer> viewer = _testContext.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.CropperState, state));

            // Re-render with an attribute that does not affect ShouldReinitialize
            viewer.ReRender(parameters => parameters
                .Add(p => p.Class, "updated-preview"));

            // assert
            _mockCropperJsInterop.Verify(
                c => c.InitializeViewerAsync(
                    cropper.Instance.CropperComponentId,
                    It.IsAny<ElementReference>(),
                    It.IsAny<CancellationToken>(),
                    null),
                Times.Once());
            await viewer.Instance.DisposeAsync();
        }

        [Fact]
        public async Task Should_Skip_Initialize_When_Not_Rendered_Or_Interop_Missing()
        {
            // arrange
            CropperState state = new();
            IRenderedComponent<CropperComponent> cropper = _testContext.GetIRenderedComponent<CropperComponent>();

            // Unrendered viewer subscribed via OnParametersSet -> IsElementRendered is false
            TestableCropperViewer unrenderedViewer = new(state);
            unrenderedViewer.InvokeOnParametersSet();

            // act & assert (unrendered path)
            await state.NotifyCropperInitializedAsync(cropper.Instance);
            _mockCropperJsInterop.Verify(
                c => c.InitializeViewerAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<ElementReference>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>()),
                Times.Never());
            await unrenderedViewer.DisposeAsync();

            // Rendered viewer without ICropperJsInterop registered -> cropperJsInterop is null
            using BunitContextScope bareScope = new();
            IRenderedComponent<CropperViewer> bareViewer = bareScope.Context.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.CropperState, state));
            bareViewer.Markup.Should().Contain("<div");
            await bareViewer.Instance.DisposeAsync();

            IRenderedComponent<CropperViewer> bareStandaloneViewer = bareScope.Context.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.Selection, "#bare-selection"));
            bareStandaloneViewer.Markup.Should().Contain("<cropper-viewer");
            await bareStandaloneViewer.Instance.DisposeAsync();
        }

        [Fact]
        public async Task Should_Skip_Initialize_When_Disposed_Or_CropperState_Cleared_Mid_Notification()
        {
            // arrange: first subscriber disposes the viewer before its handler runs in the multicast snapshot
            CropperState disposeRaceState = new();
            IRenderedComponent<CropperComponent> cropper = _testContext.GetIRenderedComponent<CropperComponent>();
            IRenderedComponent<CropperViewer>? disposedViewer = null;

            disposeRaceState.CropperInitialized += async _ =>
            {
                if (disposedViewer is not null)
                {
                    await disposedViewer.Instance.DisposeAsync();
                }
            };

            disposedViewer = _testContext.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.CropperState, disposeRaceState));

            // arrange: first subscriber clears CropperState before viewer's handler runs in the multicast snapshot
            CropperState clearedState = new();
            IRenderedComponent<CropperViewer>? clearedViewer = null;

            clearedState.CropperInitialized += _ =>
            {
                if (clearedViewer is not null)
                {
                    clearedViewer.ReRender(parameters => parameters.Add(p => p.CropperState, null));
                }

                return ValueTask.CompletedTask;
            };

            clearedViewer = _testContext.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.CropperState, clearedState));

            // act
            await disposeRaceState.NotifyCropperInitializedAsync(cropper.Instance);
            await clearedState.NotifyCropperInitializedAsync(cropper.Instance);

            // assert
            _mockCropperJsInterop.Verify(
                c => c.InitializeViewerAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<ElementReference>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>()),
                Times.Never());
            await clearedViewer.Instance.DisposeAsync();
        }

        [Fact]
        public async Task Should_Isolate_Failing_Viewer_Callback_During_NotifyCropperInitializedAsync()
        {
            // arrange
            CropperState state = new();
            IRenderedComponent<CropperComponent> cropper = _testContext.GetIRenderedComponent<CropperComponent>();
            bool secondNotified = false;

            state.CropperInitialized += _ => throw new JSException("Viewer callback failed");
            state.CropperInitialized += _ =>
            {
                secondNotified = true;
                return ValueTask.CompletedTask;
            };

            // act
            Func<Task> act = async () => await state.NotifyCropperInitializedAsync(cropper.Instance);
            Func<Task> nullAct = async () => await state.NotifyCropperInitializedAsync(null!);

            // assert
            await act.Should().NotThrowAsync();
            await nullAct.Should().ThrowAsync<ArgumentNullException>().WithParameterName("cropperComponent");
            secondNotified.Should().BeTrue();
        }

        [Fact]
        public async Task Should_Pass_Empty_ViewerElementOptions_When_Previously_Applied_Options_Revert_To_Null()
        {
            // arrange
            CropperState state = new();
            IRenderedComponent<CropperComponent> cropper = _testContext.GetIRenderedComponent<CropperComponent>();
            IRenderedComponent<CropperViewer> viewer = _testContext.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.CropperState, state)
                .Add(p => p.Resize, CropperViewerResize.Both)
                .Add(p => p.Slottable, true)
                .Add(p => p.ThemeColor, "#39f")
                .Add(p => p.Hidden, true)
                .Add(p => p.ShadowRootMode, "open"));

            await state.NotifyCropperInitializedAsync(cropper.Instance);

            // act: revert all 5 options back to null (must send empty ViewerElementOptions to clear DOM attributes)
            viewer.ReRender(parameters => parameters
                .Add(p => p.CropperState, state)
                .Add(p => p.Resize, (CropperViewerResize?)null)
                .Add(p => p.Slottable, (bool?)null)
                .Add(p => p.ThemeColor, (string?)null)
                .Add(p => p.Hidden, (bool?)null)
                .Add(p => p.ShadowRootMode, (string?)null));

            // act: subsequent re-init with options still null uses the options-less overload again
            viewer.ReRender(parameters => parameters
                .Add(p => p.CropperState, state)
                .Add(p => p.ActiveSelectionVersion, 1));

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
                    null),
                Times.Once());
            _mockCropperJsInterop.Verify(
                c => c.InitializeViewerAsync(
                    cropper.Instance.CropperComponentId,
                    It.IsAny<ElementReference>(),
                    It.Is<ViewerElementOptions>(o =>
                        o.Resize == null
                        && o.Slottable == null
                        && o.ThemeColor == null
                        && o.Hidden == null
                        && o.ShadowRootMode == null),
                    It.IsAny<CancellationToken>(),
                    null),
                Times.Once());
            _mockCropperJsInterop.Verify(
                c => c.InitializeViewerAsync(
                    cropper.Instance.CropperComponentId,
                    It.IsAny<ElementReference>(),
                    It.IsAny<CancellationToken>(),
                    null),
                Times.Once());
            await viewer.Instance.DisposeAsync();
        }

        [Fact]
        public async Task Should_Unobserve_Viewer_Resize_When_Disposed_During_SyncStandaloneViewerAsync()
        {
            // arrange
            TaskCompletionSource<bool> syncGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource postSyncUnobserveDone = new(TaskCreationOptions.RunContinuationsAsynchronously);
            int unobserveCount = 0;

            _mockCropperJsInterop
                .Setup(c => c.SyncStandaloneViewerAsync(It.IsAny<ElementReference>(), It.IsAny<CancellationToken>()))
                .Returns(() => new ValueTask<bool>(syncGate.Task));
            _mockCropperJsInterop
                .Setup(c => c.UnobserveViewerResizeAsync(It.IsAny<ElementReference>(), It.IsAny<CancellationToken>()))
                .Callback(() =>
                {
                    if (Interlocked.Increment(ref unobserveCount) >= 2)
                    {
                        postSyncUnobserveDone.TrySetResult();
                    }
                })
                .Returns(ValueTask.CompletedTask);

            IRenderedComponent<CropperViewer> viewer = _testContext.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.Selection, "#race-selection"));

            // act: dispose while SyncStandaloneViewerAsync is in-flight, then complete sync
            await viewer.Instance.DisposeAsync();
            syncGate.SetResult(true);
            await postSyncUnobserveDone.Task.WaitAsync(TimeSpan.FromSeconds(5));

            // assert: initial DisposeAsync unobserve + post-await disposal race unobserve
            _mockCropperJsInterop.Verify(
                c => c.UnobserveViewerResizeAsync(viewer.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Exactly(2));
        }

        [Fact]
        public async Task Should_Unobserve_Viewer_Resize_When_Disposed_During_InitializeViewerAsync()
        {
            // arrange
            CropperState state = new();
            IRenderedComponent<CropperComponent> cropper = _testContext.GetIRenderedComponent<CropperComponent>();
            TaskCompletionSource initGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource postInitUnobserveDone = new(TaskCreationOptions.RunContinuationsAsynchronously);
            int unobserveCount = 0;

            _mockCropperJsInterop
                .Setup(c => c.InitializeViewerAsync(
                    cropper.Instance.CropperComponentId,
                    It.IsAny<ElementReference>(),
                    It.IsAny<CancellationToken>(),
                    null))
                .Returns(() => new ValueTask(initGate.Task));
            _mockCropperJsInterop
                .Setup(c => c.UnobserveViewerResizeAsync(It.IsAny<ElementReference>(), It.IsAny<CancellationToken>()))
                .Callback(() =>
                {
                    if (Interlocked.Increment(ref unobserveCount) >= 2)
                    {
                        postInitUnobserveDone.TrySetResult();
                    }
                })
                .Returns(ValueTask.CompletedTask);

            IRenderedComponent<CropperViewer> viewer = _testContext.GetIRenderedComponent<CropperViewer>(parameters => parameters
                .Add(p => p.CropperState, state));

            // act: trigger InitializeViewerAsync, dispose while in-flight, then complete initialize
            Task notifyTask = state.NotifyCropperInitializedAsync(cropper.Instance).AsTask();
            await viewer.Instance.DisposeAsync();
            initGate.SetResult();
            await notifyTask.WaitAsync(TimeSpan.FromSeconds(5));
            await postInitUnobserveDone.Task.WaitAsync(TimeSpan.FromSeconds(5));

            // assert: initial DisposeAsync unobserve + post-await disposal race unobserve
            _mockCropperJsInterop.Verify(
                c => c.UnobserveViewerResizeAsync(viewer.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Exactly(2));
        }

        private sealed class TestableCropperViewer : CropperViewer
        {
            public TestableCropperViewer(CropperState state)
            {
                CropperState = state;
            }

            public void InvokeOnParametersSet() => OnParametersSet();
        }
    }
}
