using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Bogus;
using Bunit;
using Cropper.Blazor.Components;
using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;
using Xunit;

#if NET8_0_OR_GREATER
using FakeNavigationManager = Bunit.TestDoubles.BunitNavigationManager;
#else
using Bunit.TestDoubles;
#endif

namespace Cropper.Blazor.UnitTests.Services
{
    public class UrlImageInterop_Should : BaseJsInteropService, IDisposable
    {
        private readonly Faker _faker;
        private readonly IUrlImageInterop _urlImageInterop;
        private const string PathToCropperModule = "_content/Cropper.Blazor/cropperJsInterop.min.js";
        private static string DefaultPathToCropperModule => Path.Combine("http:localhost", PathToCropperModule);

        public UrlImageInterop_Should() : base()
        {
            _faker = new Faker();

            FakeNavigationManager fakeNavigationManager = _testContext.Services.GetRequiredService<FakeNavigationManager>();
            _urlImageInterop = new Faker<IUrlImageInterop>()
                .CustomInstantiator(f => new UrlImageInterop(_testContext.JSInterop.JSRuntime, fakeNavigationManager, new CropperJsInteropOptions()))
                .Generate();
        }

        [Fact]
        public async Task Verify_GetImageUsingStreamingInBackgroundAsync_From_BrowserFile()
        {
            // arrange
            long maxAllowedSize = _faker.Random.Long(1, 1024);
            CancellationToken cancellationToken = new();
            Mock<IBrowserFile> mockImageFile = new();
            string expectedText = _faker.Random.Word();
            MemoryStream stream = new(Encoding.UTF8.GetBytes(expectedText));

            mockImageFile
                .Setup(m => m.OpenReadStream(maxAllowedSize, cancellationToken))
                .Returns(stream);

            _testContext.JSInterop
                .SetupVoid("cropperUrlImageHelper.getImageUsingStreamingInBackground",
                    invocation => invocation.Arguments.Count == 3 &&
                        invocation.Arguments[0] is DotNetStreamReference &&
                        invocation.Arguments[1] is DotNetObjectReference<ImageReceiver> &&
                        invocation.Arguments[2] is null)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            ImageReceiver receiver = await _urlImageInterop.GetImageUsingStreamingInBackgroundAsync(
                mockImageFile.Object,
                maxAllowedSize,
                cancellationToken);

            // assert
            receiver.Should().NotBeNull();
            receiver.CompleteImageTransfer();
        }

        [Fact]
        public async Task Verify_GetImageUsingStreamingInBackgroundAsync_From_Stream()
        {
            // arrange
            using MemoryStream stream = new(Encoding.UTF8.GetBytes("image-bytes"));

            _testContext.JSInterop
                .SetupVoid("cropperUrlImageHelper.getImageUsingStreamingInBackground",
                    invocation => invocation.Arguments.Count == 3 &&
                        invocation.Arguments[0] is DotNetStreamReference &&
                        invocation.Arguments[1] is DotNetObjectReference<ImageReceiver> &&
                        invocation.Arguments[2] is null)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            ImageReceiver receiver = await _urlImageInterop.GetImageUsingStreamingInBackgroundAsync(
                stream,
                leaveOpen: true);

            // assert
            receiver.Should().NotBeNull();
            receiver.CompleteImageTransfer();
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
            ElementReference inputElement = new(Guid.NewGuid().ToString());
            int fileIndex = 0;

            _testContext.JSInterop
                .SetupVoid("cropperUrlImageHelper.getImageFromInputElementInBackground",
                    invocation => invocation.Arguments.Count == 4 &&
                        invocation.Arguments[0] is ElementReference &&
                        invocation.Arguments[1] is DotNetObjectReference<ImageReceiver> &&
                        invocation.Arguments[2] is int idx && idx == fileIndex &&
                        invocation.Arguments[3] is null)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            ImageReceiver receiver = await _urlImageInterop.GetImageFromInputElementInBackgroundAsync(
                inputElement,
                fileIndex);

            // assert
            receiver.Should().NotBeNull();
            receiver.CompleteImageTransfer();
        }

        [Fact]
        public async Task Throw_ArgumentOutOfRangeException_When_FileIndex_Is_Negative()
        {
            // arrange
            ElementReference inputElement = new(Guid.NewGuid().ToString());

            // act
            Func<Task> act = async () => await _urlImageInterop.GetImageFromInputElementInBackgroundAsync(inputElement, -1);

            // assert
            await act.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("fileIndex");
        }

        [Fact]
        public async Task Throw_ArgumentOutOfRangeException_When_MaximumReceiveChunkSize_Is_Not_Positive()
        {
            // arrange
            ElementReference inputElement = new(Guid.NewGuid().ToString());
            using MemoryStream stream = new(new byte[] { 1, 2, 3 });

            // act
            Func<Task> streamAct = async () => await _urlImageInterop.GetImageUsingStreamingInBackgroundAsync(stream, maximumReceiveChunkSize: 0);
            Func<Task> inputAct = async () => await _urlImageInterop.GetImageFromInputElementInBackgroundAsync(inputElement, maximumReceiveChunkSize: -16);

            // assert
            await streamAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
            await inputAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
        }

        [Fact]
        public async Task Verify_Explicit_MaximumReceiveChunkSize_Is_Forwarded()
        {
            // arrange
            ElementReference inputElement = new(Guid.NewGuid().ToString());
            int explicitChunkSize = 16384;

            _testContext.JSInterop
                .SetupVoid("cropperUrlImageHelper.getImageFromInputElementInBackground", invocation =>
                    invocation.Arguments.Count == 4 &&
                    Equals(invocation.Arguments[2], 0) &&
                    Equals(invocation.Arguments[3], explicitChunkSize))
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            ImageReceiver receiver = await _urlImageInterop.GetImageFromInputElementInBackgroundAsync(
                inputElement,
                fileIndex: 0,
                maximumReceiveChunkSize: explicitChunkSize);

            // assert
            receiver.Should().NotBeNull();
            receiver.CompleteImageTransfer();
        }

        [Theory]
        [InlineData("blob:https://localhost/lower")]
        [InlineData("BLOB:https://localhost/upper")]
        public async Task Verify_RevokeObjectUrlAsync_For_Blob_Url(string url)
        {
            // arrange
            _testContext.JSInterop
                .SetupVoid("cropperUrlImageHelper.revokeObjectUrl", url)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _urlImageInterop.RevokeObjectUrlAsync(url);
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

            // assert: zero JS interop calls made
            _testContext.JSInterop.Invocations.Should().BeEmpty();
        }

        [Fact]
        public async Task Verify_RevokeObjectUrlFromElementAsync()
        {
            // arrange
            ElementReference element = new(Guid.NewGuid().ToString());

            _testContext.JSInterop
                .SetupVoid("cropperUrlImageHelper.revokeObjectUrlFromElement", element)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _urlImageInterop.RevokeObjectUrlFromElementAsync(element);
        }

        [Fact]
        public async Task Verify_RevokeObjectUrlFromElementAsync_Skips_Interop_For_Default_ElementReference()
        {
            // act
            await _urlImageInterop.RevokeObjectUrlFromElementAsync(default);

            // assert: zero JS interop calls made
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
                .Setup(js => js.InvokeAsync<IJSObjectReference>("import", It.IsAny<CancellationToken>(), It.IsAny<object?[]>()))
                .ThrowsAsync(teardownException);
#pragma warning restore BL0016

            FakeNavigationManager fakeNavigationManager = _testContext.Services.GetRequiredService<FakeNavigationManager>();
            UrlImageInterop urlImageInterop = new(disconnectedJsRuntime.Object, fakeNavigationManager, new CropperJsInteropOptions());
            ElementReference element = new(Guid.NewGuid().ToString());

            // act
            Func<Task> revokeUrlAct = async () => await urlImageInterop.RevokeObjectUrlAsync("blob:https://localhost/test");
            Func<Task> revokeElementAct = async () => await urlImageInterop.RevokeObjectUrlFromElementAsync(element);

            // assert
            await revokeUrlAct.Should().NotThrowAsync();
            await revokeElementAct.Should().NotThrowAsync();
        }

        [Fact]
        public async Task Verify_DisposeAsync()
        {
            // arrange
            FakeNavigationManager fakeNavigationManager = _testContext.Services.GetRequiredService<FakeNavigationManager>();
            UrlImageInterop urlImageInterop = new(_testContext.JSInterop.JSRuntime, fakeNavigationManager, new CropperJsInteropOptions());

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await urlImageInterop.TryLoadModuleAsync();
            await urlImageInterop.DisposeAsync();
        }

        public void Dispose()
        {
            _testContext.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
