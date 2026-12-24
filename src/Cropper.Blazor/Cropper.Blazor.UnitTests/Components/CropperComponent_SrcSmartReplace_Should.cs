using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using Cropper.Blazor.Base;
using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Moq;
using Xunit;
using ErrorEventArgs = Microsoft.AspNetCore.Components.Web.ErrorEventArgs;

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperComponent_SrcSmartReplace_Should : CropperComponentTestBase
    {
        [Fact]
        public void Should_Freeze_InitialImageSrc_And_Replace_In_Place_When_Src_Changes_After_Init()
        {
            // arrange
            List<string> parentChangedSrcs = new();
            IRenderedComponent<CropperComponent> cropper = RenderCropper(p => p
                .Add(c => c.Src, "images/initial.jpg")
                .Add(c => c.SrcChanged, EventCallback.Factory.Create<string>(this, url => parentChangedSrcs.Add(url))));
            Guid cropperId = GetCropperId(cropper);
            IElement img = cropper.Find("img");

            img.GetAttribute("src").Should().Be("images/initial.jpg");
            img.TriggerEvent("onload", new ProgressEventArgs());

            // act
            cropper.ReRender(p => p
                .Add(c => c.Src, "images/updated.jpg")
                .Add(c => c.SrcChanged, EventCallback.Factory.Create<string>(this, url => parentChangedSrcs.Add(url))));
            cropper.ReRender(p => p
                .Add(c => c.Src, "images/updated.jpg")
                .Add(c => c.SrcChanged, EventCallback.Factory.Create<string>(this, url => parentChangedSrcs.Add(url))));
            cropper.ReRender(p => p
                .Add(c => c.Src, string.Empty)
                .Add(c => c.SrcChanged, EventCallback.Factory.Create<string>(this, url => parentChangedSrcs.Add(url))));

            // assert: parent-driven Src updates must not bounce SrcChanged back to parent
            parentChangedSrcs.Should().BeEmpty();
            cropper.Find("img").GetAttribute("src").Should().Be("images/initial.jpg");
            _mockCropperJsInterop.Verify(
                c => c.InitCropperAsync(
                    cropperId,
                    It.IsAny<ElementReference>(),
                    It.IsAny<Options>(),
                    It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()),
                Times.Once());
            _mockCropperJsInterop.Verify(
                c => c.ReplaceAsync(cropperId, "images/updated.jpg", It.IsAny<CancellationToken>()),
                Times.Once());

            // act & assert: disconnect during parameter-driven ReplaceAsync is safely ignored
            _mockCropperJsInterop
                .Setup(c => c.ReplaceAsync(cropperId, "images/disconnected.jpg", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new JSDisconnectedException("Circuit disconnected"));

            Action actDisconnected = () => cropper.ReRender(p => p.Add(c => c.Src, "images/disconnected.jpg"));
            actDisconnected.Should().NotThrow();
        }

        [Fact]
        public async Task Should_Invoke_SrcChanged_On_Imperative_Replacements_Without_Mutating_Src()
        {
            // arrange
            List<string> changedSrcs = new();
            const string streamBlobUrl = "blob:https://localhost/stream-replaced";
            const string inputBlobUrl = "blob:https://localhost/input-replaced";

            _mockCropperJsInterop
                .Setup(c => c.ReplaceImageInBackgroundAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<DotNetStreamReference>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>(),
                    It.IsAny<bool>()))
                .Returns<Guid, DotNetStreamReference, DotNetObjectReference<ImageReceiver>, CancellationToken, int?, bool>(
                    async (_, _, receiverRef, _, _, _) =>
                    {
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(Encoding.UTF8.GetBytes(streamBlobUrl));
                    });

            _mockCropperJsInterop
                .Setup(c => c.ReplaceImageFromInputElementInBackgroundAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<ElementReference>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    It.IsAny<int>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>(),
                    It.IsAny<bool>()))
                .Returns<Guid, ElementReference, DotNetObjectReference<ImageReceiver>, int, CancellationToken, int?, bool>(
                    async (_, _, receiverRef, _, _, _, _) =>
                    {
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(Encoding.UTF8.GetBytes(inputBlobUrl));
                    });

            IRenderedComponent<CropperComponent> cropper = RenderCropper(p => p
                .Add(c => c.Src, "images/initial.jpg")
                .Add(c => c.SrcChanged, EventCallback.Factory.Create<string>(this, url => changedSrcs.Add(url))));
            Guid cropperId = GetCropperId(cropper);
            await cropper.Find("img").TriggerEventAsync("onload", new ProgressEventArgs());

            // act
            await cropper.Instance.ReplaceAsync("images/manual.jpg");
            // Re-rendering with the same URL should not trigger a duplicate ReplaceAsync
            cropper.ReRender(p => p
                .Add(c => c.Src, "images/manual.jpg")
                .Add(c => c.SrcChanged, EventCallback.Factory.Create<string>(this, url => changedSrcs.Add(url))));

            using MemoryStream stream = new(Encoding.UTF8.GetBytes("image-data"));
            using ImageReceiver streamReceiver = await cropper.Instance.ReplaceInBackgroundAsync(stream);
            string actualStreamUrl = await streamReceiver.GetObjectUrlAsync();

            ElementReference inputElement = new(Guid.NewGuid().ToString());
            string actualInputUrl = await cropper.Instance.ReplaceFromInputElementAsync(inputElement);

            // assert
            actualStreamUrl.Should().Be(streamBlobUrl);
            actualInputUrl.Should().Be(inputBlobUrl);
            changedSrcs.Should().Equal("images/manual.jpg", streamBlobUrl, inputBlobUrl);
            cropper.Find("img").GetAttribute("src").Should().Be("images/initial.jpg");
            _mockCropperJsInterop.Verify(
                c => c.ReplaceAsync(cropperId, "images/manual.jpg", It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Should_Reset_IsInitialized_On_DestroyAsync_And_Allow_Rebuild_With_New_Src()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropper = RenderCropper(p => p
                .Add(c => c.Src, "images/first.jpg"));
            Guid cropperId = GetCropperId(cropper);
            await cropper.Find("img").TriggerEventAsync("onload", new ProgressEventArgs());

            // act
            await cropper.Instance.DestroyAsync();
            cropper.ReRender(p => p.Add(c => c.Src, "images/rebuilt.jpg"));
            IElement rebuiltImg = cropper.Find("img");
            await rebuiltImg.TriggerEventAsync("onload", new ProgressEventArgs());

            // assert
            rebuiltImg.GetAttribute("src").Should().Be("images/rebuilt.jpg");
            _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperId, It.IsAny<CancellationToken>()), Times.Once());
            _mockCropperJsInterop.Verify(
                c => c.ReplaceAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never());
            _mockCropperJsInterop.Verify(
                c => c.InitCropperAsync(
                    cropperId,
                    It.IsAny<ElementReference>(),
                    It.IsAny<Options>(),
                    It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()),
                Times.Exactly(2));
        }

        [Fact]
        public void Should_Reset_IsInitialized_On_IsErrorLoadImage_And_Recover_Cleanly()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropper = RenderCropper(p => p
                .Add(c => c.Src, "images/valid.jpg")
                .Add(c => c.ErrorLoadImageSrc, "images/error.jpg"));
            Guid cropperId = GetCropperId(cropper);
            cropper.Find("img").TriggerEvent("onload", new ProgressEventArgs());

            // act: transition to error state and recover with a new image
            cropper.Find("img").TriggerEvent("onerror", new ErrorEventArgs());
            cropper.ReRender(p => p
                .Add(c => c.Src, "images/valid.jpg")
                .Add(c => c.ErrorLoadImageSrc, "images/error.jpg")
                .Add(c => c.IsErrorLoadImage, true));
            cropper.ReRender(p => p
                .Add(c => c.Src, "images/recovered.jpg")
                .Add(c => c.ErrorLoadImageSrc, "images/error.jpg")
                .Add(c => c.IsErrorLoadImage, false));

            IElement recoveredImg = cropper.Find("img");
            recoveredImg.TriggerEvent("onload", new ProgressEventArgs());

            // assert
            recoveredImg.GetAttribute("src").Should().Be("images/recovered.jpg");
            _mockCropperJsInterop.Verify(
                c => c.ReplaceAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never());
            _mockCropperJsInterop.Verify(
                c => c.InitCropperAsync(
                    cropperId,
                    It.IsAny<ElementReference>(),
                    It.IsAny<Options>(),
                    It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()),
                Times.Exactly(2));
        }

        [Fact]
        public void Should_Destroy_Initialized_Cropper_When_IsErrorLoadImage_Becomes_True()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropper = RenderCropper(p => p
                .Add(c => c.Src, "images/valid.jpg")
                .Add(c => c.ErrorLoadImageSrc, "images/error.jpg"));
            Guid cropperId = GetCropperId(cropper);
            cropper.Find("img").TriggerEvent("onload", new ProgressEventArgs());

            // act: transition directly to error state while cropper is initialized
            cropper.ReRender(p => p
                .Add(c => c.Src, "images/valid.jpg")
                .Add(c => c.ErrorLoadImageSrc, "images/error.jpg")
                .Add(c => c.IsErrorLoadImage, true));

            // assert
            _mockCropperJsInterop.Verify(
                c => c.DestroyAsync(cropperId, It.IsAny<CancellationToken>()),
                Times.Once());
        }
    }
}
