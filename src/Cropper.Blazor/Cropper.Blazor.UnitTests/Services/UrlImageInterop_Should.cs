using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Services;
using Cropper.Blazor.UnitTests.TestSupport;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Services
{
    public class UrlImageInterop_Should : JsInteropTestBase
    {
        private readonly IUrlImageInterop _urlImageInterop;

        public UrlImageInterop_Should()
        {
            _urlImageInterop = new UrlImageInterop(
                _testContext.JSInterop.JSRuntime,
                NavigationManager,
                new CropperJsInteropOptions());
        }

        [Fact]
        public async Task Verify_GetImageUsingStreamingInBackgroundAsync_From_BrowserFile()
        {
            // arrange
            long maxAllowedSize = _faker.Random.Long(1, 1024);
            CancellationToken cancellationToken = new();
            Mock<IBrowserFile> mockImageFile = new();
            string expectedText = _faker.Random.Word();
            using MemoryStream stream = new(Encoding.UTF8.GetBytes(expectedText));

            mockImageFile
                .Setup(m => m.OpenReadStream(maxAllowedSize, cancellationToken))
                .Returns(stream);

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.GetImageUsingStreamingInBackground,
                    invocation => invocation.Arguments.Count == 3 &&
                        invocation.Arguments[0] is DotNetStreamReference &&
                        invocation.Arguments[1] is DotNetObjectReference<ImageReceiver> &&
                        invocation.Arguments[2] is null)
                .SetVoidResult();

            SetupCropperModule();

            // act
            using ImageReceiver receiver = await _urlImageInterop.GetImageUsingStreamingInBackgroundAsync(
                mockImageFile.Object,
                maxAllowedSize,
                cancellationToken);

            // assert
            receiver.Should().NotBeNull();
            receiver.CompleteImageTransfer();
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.GetImageUsingStreamingInBackground, 1);
        }

        [Fact]
        public async Task Verify_GetImageUsingStreamingInBackgroundAsync_From_Stream()
        {
            // arrange
            using MemoryStream stream = new(Encoding.UTF8.GetBytes("image-bytes"));

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.GetImageUsingStreamingInBackground,
                    invocation => invocation.Arguments.Count == 3 &&
                        invocation.Arguments[0] is DotNetStreamReference &&
                        invocation.Arguments[1] is DotNetObjectReference<ImageReceiver> &&
                        invocation.Arguments[2] is null)
                .SetVoidResult();

            SetupCropperModule();

            // act
            using ImageReceiver receiver = await _urlImageInterop.GetImageUsingStreamingInBackgroundAsync(
                stream,
                leaveOpen: true);

            // assert
            receiver.Should().NotBeNull();
            receiver.CompleteImageTransfer();
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.GetImageUsingStreamingInBackground, 1);
        }

        [Fact]
        public async Task Throw_ArgumentNullException_When_BrowserFile_Or_Stream_Is_Null()
        {
            // act & assert
            Func<Task> nullFileAct = async () => await _urlImageInterop.GetImageUsingStreamingInBackgroundAsync((IBrowserFile)null!);
            Func<Task> nullStreamAct = async () => await _urlImageInterop.GetImageUsingStreamingInBackgroundAsync((Stream)null!);

            await nullFileAct.Should().ThrowAsync<ArgumentNullException>().WithParameterName("imageFile");
            await nullStreamAct.Should().ThrowAsync<ArgumentNullException>().WithParameterName("imageStream");
        }

        [Fact]
        public async Task Verify_GetImageFromInputElementInBackgroundAsync()
        {
            // arrange
            ElementReference inputElement = CreateElementRef();
            int fileIndex = 0;

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.GetImageFromInputElementInBackground,
                    invocation => invocation.Arguments.Count == 4 &&
                        invocation.Arguments[0] is ElementReference &&
                        invocation.Arguments[1] is DotNetObjectReference<ImageReceiver> &&
                        invocation.Arguments[2] is int idx && idx == fileIndex &&
                        invocation.Arguments[3] is null)
                .SetVoidResult();

            SetupCropperModule();

            // act
            using ImageReceiver receiver = await _urlImageInterop.GetImageFromInputElementInBackgroundAsync(
                inputElement,
                fileIndex);

            // assert
            receiver.Should().NotBeNull();
            receiver.CompleteImageTransfer();
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.GetImageFromInputElementInBackground, 1);
        }

        [Fact]
        public async Task Verify_GetImageObjectUrlFromInputElementAsync()
        {
            // arrange
            ElementReference inputElement = CreateElementRef();
            const string expectedUrl = "blob:https://localhost/input-file-object-url";

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.GetImageFromInputElementInBackground, invocation =>
                {
                    if (invocation.Arguments.Count == 4
                        && invocation.Arguments[0] is ElementReference
                        && invocation.Arguments[1] is DotNetObjectReference<ImageReceiver> receiverRef
                        && invocation.Arguments[2] is int idx && idx == 0
                        && invocation.Arguments[3] is null)
                    {
                        receiverRef.Value.CompleteImageTransferWithChunkAsync(Encoding.UTF8.GetBytes(expectedUrl)).GetAwaiter().GetResult();
                        return true;
                    }

                    return false;
                })
                .SetVoidResult();

            SetupCropperModule();

            // act
            string actualUrl = await _urlImageInterop.GetImageObjectUrlFromInputElementAsync(inputElement);

            // assert
            actualUrl.Should().Be(expectedUrl);
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.GetImageFromInputElementInBackground, 1);
        }

        [Fact]
        public async Task Throw_ArgumentOutOfRangeException_When_FileIndex_Is_Negative()
        {
            // arrange
            ElementReference inputElement = CreateElementRef();

            // act
            Func<Task> act = async () => await _urlImageInterop.GetImageFromInputElementInBackgroundAsync(inputElement, -1);

            // assert
            await act.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("fileIndex");
        }

        [Fact]
        public async Task Throw_ArgumentOutOfRangeException_When_MaximumReceiveChunkSize_Is_Not_Positive()
        {
            // arrange
            ElementReference inputElement = CreateElementRef();
            using MemoryStream stream = new(new byte[] { 1, 2, 3 });
            Mock<IBrowserFile> mockImageFile = new();

            // act
            Func<Task> fileAct = async () => await _urlImageInterop.GetImageUsingStreamingInBackgroundAsync(mockImageFile.Object, maximumReceiveChunkSize: 0);
            Func<Task> streamAct = async () => await _urlImageInterop.GetImageUsingStreamingInBackgroundAsync(stream, maximumReceiveChunkSize: 0);
            Func<Task> inputAct = async () => await _urlImageInterop.GetImageFromInputElementInBackgroundAsync(inputElement, maximumReceiveChunkSize: -16);

            // assert
            await fileAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
            mockImageFile.Verify(m => m.OpenReadStream(It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
            await streamAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
            await inputAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
        }

        [Fact]
        public async Task Verify_Explicit_MaximumReceiveChunkSize_Is_Forwarded()
        {
            // arrange
            ElementReference inputElement = CreateElementRef();
            int explicitChunkSize = 16384;

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.GetImageFromInputElementInBackground, invocation =>
                    invocation.Arguments.Count == 4 &&
                    Equals(invocation.Arguments[2], 0) &&
                    Equals(invocation.Arguments[3], explicitChunkSize))
                .SetVoidResult();

            SetupCropperModule();

            // act
            using ImageReceiver receiver = await _urlImageInterop.GetImageFromInputElementInBackgroundAsync(
                inputElement,
                fileIndex: 0,
                maximumReceiveChunkSize: explicitChunkSize);

            // assert
            receiver.Should().NotBeNull();
            receiver.CompleteImageTransfer();
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.GetImageFromInputElementInBackground, 1);
        }

        [Theory]
        [InlineData("blob:https://localhost/lower")]
        [InlineData("BLOB:https://localhost/upper")]
        public async Task Verify_RevokeObjectUrlAsync_For_Blob_Url(string url)
        {
            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.RevokeObjectUrl,
                () => _urlImageInterop.RevokeObjectUrlAsync(url).AsTask(),
                url);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("images/static.jpg")]
        [InlineData("data:image/png;base64,AAAA")]
        public async Task Verify_RevokeObjectUrlAsync_Skips_Interop_For_Non_Blob_Url(string? url)
        {
            // act
            await _urlImageInterop.RevokeObjectUrlAsync(url);

            // assert
            _testContext.JSInterop.Invocations.Should().BeEmpty();
        }

        [Fact]
        public async Task Verify_RevokeObjectUrlFromElementAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.RevokeObjectUrlFromElement,
                () => _urlImageInterop.RevokeObjectUrlFromElementAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_RevokeObjectUrlFromElementAsync_Skips_Interop_For_Default_ElementReference()
        {
            // act
            await _urlImageInterop.RevokeObjectUrlFromElementAsync(default);

            // assert
            _testContext.JSInterop.Invocations.Should().BeEmpty();
        }

        [Theory]
        [InlineData(typeof(JSDisconnectedException))]
        [InlineData(typeof(TaskCanceledException))]
        [InlineData(typeof(ObjectDisposedException))]
        public async Task Verify_Revoke_Methods_Ignore_Teardown_Exceptions(Type exceptionType)
        {
            // arrange
            Exception teardownException = exceptionType == typeof(JSDisconnectedException)
                ? new JSDisconnectedException("Circuit disconnected")
                : exceptionType == typeof(TaskCanceledException)
                    ? new TaskCanceledException("Circuit canceled")
                    : new ObjectDisposedException("Circuit disposed");

            Mock<IJSRuntime> disconnectedJsRuntime = new();
#pragma warning disable BL0016 // Moq expression tree setup, not a runtime JS interop invocation
            disconnectedJsRuntime
                .Setup(js => js.InvokeAsync<IJSObjectReference>(CropperJsInteropMethods.ImportModule, It.IsAny<CancellationToken>(), It.IsAny<object?[]>()))
                .ThrowsAsync(teardownException);
#pragma warning restore BL0016

            UrlImageInterop urlImageInterop = new(disconnectedJsRuntime.Object, NavigationManager, new CropperJsInteropOptions());
            ElementReference element = CreateElementRef();

            // act
            Func<Task> revokeUrlAct = async () => await urlImageInterop.RevokeObjectUrlAsync("blob:https://localhost/test");
            Func<Task> revokeElementAct = async () => await urlImageInterop.RevokeObjectUrlFromElementAsync(element);

            // assert
            await revokeUrlAct.Should().NotThrowAsync();
            await revokeElementAct.Should().NotThrowAsync();
        }

        [Fact]
        public async Task Verify_ReadInputFileInChunksInBackgroundAsync()
        {
            // arrange
            ElementReference inputElement = CreateElementRef();
            byte[] expectedPayload = Encoding.UTF8.GetBytes("chunked-file-bytes");

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.ReadInputFileInChunks, invocation =>
                {
                    if (invocation.Arguments.Count == 4
                        && invocation.Arguments[0] is ElementReference
                        && invocation.Arguments[1] is DotNetObjectReference<ImageReceiver> receiverRef
                        && invocation.Arguments[2] is int idx && idx == 0
                        && invocation.Arguments[3] is null)
                    {
                        receiverRef.Value.CompleteImageTransferWithChunkAsync(expectedPayload).GetAwaiter().GetResult();
                        return true;
                    }

                    return false;
                })
                .SetVoidResult();

            SetupCropperModule();

            // act
            using ImageReceiver receiver = await _urlImageInterop.ReadInputFileInChunksInBackgroundAsync(inputElement);
            using MemoryStream ms = await receiver.GetImageChunkStreamAsync();

            // assert
            ms.ToArray().Should().Equal(expectedPayload);
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.ReadInputFileInChunks, 1);
        }

        [Fact]
        public async Task Verify_ReadInputFileInChunksInBackgroundAsync_Forwards_ChunkSize_And_Validates()
        {
            // arrange
            ElementReference inputElement = CreateElementRef();
            const int explicitChunkSize = 8192;

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.ReadInputFileInChunks, invocation =>
                    invocation.Arguments.Count == 4 &&
                    Equals(invocation.Arguments[2], 0) &&
                    Equals(invocation.Arguments[3], explicitChunkSize))
                .SetVoidResult();

            SetupCropperModule();

            // act
            using ImageReceiver receiver = await _urlImageInterop.ReadInputFileInChunksInBackgroundAsync(
                inputElement,
                maximumReceiveChunkSize: explicitChunkSize);
            Func<Task> invalidChunkAct = async () => await _urlImageInterop.ReadInputFileInChunksInBackgroundAsync(
                inputElement,
                maximumReceiveChunkSize: 0);

            // assert
            receiver.CompleteImageTransfer();
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.ReadInputFileInChunks, 1);
            await invalidChunkAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
        }

        [Fact]
        public async Task Verify_GetImageObjectUrlUsingStreamingAsync_For_File_And_Stream()
        {
            // arrange
            const string expectedBlobUrl = "blob:https://localhost/streamed-url";
            byte[] encodedUrl = Encoding.UTF8.GetBytes(expectedBlobUrl);
            Mock<IBrowserFile> mockFile = new();
            mockFile
                .Setup(f => f.OpenReadStream(It.IsAny<long>(), It.IsAny<CancellationToken>()))
                .Returns(() => new MemoryStream(new byte[] { 1, 2, 3 }));

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.GetImageUsingStreamingInBackground, invocation =>
                {
                    if (invocation.Arguments.Count == 3
                        && invocation.Arguments[1] is DotNetObjectReference<ImageReceiver> receiverRef)
                    {
                        receiverRef.Value.CompleteImageTransferWithChunkAsync(encodedUrl).GetAwaiter().GetResult();
                        return true;
                    }

                    return false;
                })
                .SetVoidResult();

            SetupCropperModule();

            // act
            string fromFileUrl = await _urlImageInterop.GetImageObjectUrlUsingStreamingAsync(mockFile.Object);
            using MemoryStream stream = new(new byte[] { 4, 5, 6 });
            string fromStreamUrl = await _urlImageInterop.GetImageObjectUrlUsingStreamingAsync(stream);

            // assert
            fromFileUrl.Should().Be(expectedBlobUrl);
            fromStreamUrl.Should().Be(expectedBlobUrl);
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.GetImageUsingStreamingInBackground, 2);
        }

        [Fact]
        public async Task Verify_DisposeAsync()
        {
            // arrange
            UrlImageInterop urlImageInterop = new(_testContext.JSInterop.JSRuntime, NavigationManager, new CropperJsInteropOptions());
            SetupCropperModule();

            // act
            await urlImageInterop.TryLoadModuleAsync();
            await urlImageInterop.DisposeAsync();

            // assert
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.ImportModule, 1);
        }
    }
}
