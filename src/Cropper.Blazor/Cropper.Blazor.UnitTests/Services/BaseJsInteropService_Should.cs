using System;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Constants;
using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Services;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Services
{
    public class BaseJsInteropService_Should : BunitTestBase
    {
        [Fact]
        public void IsBlazorServer_Should_Return_True_For_RemoteJSRuntime()
        {
            // arrange
            RemoteJSRuntime jsRuntime = new();
            TestBaseJsInterop service = new(jsRuntime, NavigationManager, new CropperJsInteropOptions());

            // act
            bool result = service.IsBlazorServer;

            // assert
            result.Should().BeTrue();
        }

        [Fact]
        public void IsBlazorServer_Should_Return_False_For_OtherJSRuntime()
        {
            // arrange
            TestBaseJsInterop service = new(_testContext.JSInterop.JSRuntime, NavigationManager, new CropperJsInteropOptions());

            // act
            bool result = service.IsBlazorServer;

            // assert
            result.Should().BeFalse();
        }

        [Fact]
        public void ResolveMaximumReceiveChunkSize_Should_Handle_All_Branches()
        {
            // arrange
            TestBaseJsInterop blazorServerService = new(new RemoteJSRuntime(), NavigationManager, new CropperJsInteropOptions());
            TestBaseJsInterop wasmService = new(_testContext.JSInterop.JSRuntime, NavigationManager, new CropperJsInteropOptions());

            // act & assert
            blazorServerService.InvokeResolveMaximumReceiveChunkSize(null).Should().Be(30 * 1024);
            blazorServerService.InvokeResolveMaximumReceiveChunkSize(4096).Should().Be(4096);
            wasmService.InvokeResolveMaximumReceiveChunkSize(null).Should().BeNull();
        }

        [Fact]
        public async Task TryLoadModuleAsync_Should_Coalesce_Concurrent_Imports()
        {
            // arrange
            TaskCompletionSource<IJSObjectReference> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
            int importCalls = 0;
            Mock<IJSObjectReference> mockModule = new();
            Mock<IJSRuntime> mockJsRuntime = new();
            mockJsRuntime
                .Setup(r => r.InvokeAsync<IJSObjectReference>(CropperJsInteropMethods.ImportModule, It.IsAny<CancellationToken>(), It.IsAny<object?[]?>()))
                .Returns(() =>
                {
                    Interlocked.Increment(ref importCalls);
                    return new ValueTask<IJSObjectReference>(tcs.Task);
                });

            await using TestBaseJsInterop service = new(mockJsRuntime.Object, NavigationManager, new CropperJsInteropOptions());

            // act
            Task firstLoad = service.TryLoadModuleAsync();
            Task secondLoad = service.TryLoadModuleAsync();
            tcs.SetResult(mockModule.Object);
            await Task.WhenAll(firstLoad, secondLoad);

            // assert
            importCalls.Should().Be(1);
        }

        [Fact]
        public async Task TryLoadModuleAsync_Should_Retry_After_Previous_Failure()
        {
            // arrange
            int importCalls = 0;
            Mock<IJSObjectReference> mockModule = new();
            Mock<IJSRuntime> mockJsRuntime = new();
            mockJsRuntime
                .Setup(r => r.InvokeAsync<IJSObjectReference>(CropperJsInteropMethods.ImportModule, It.IsAny<CancellationToken>(), It.IsAny<object?[]?>()))
                .Returns(() =>
                {
                    int attempt = Interlocked.Increment(ref importCalls);
                    if (attempt == 1)
                    {
                        return ValueTask.FromException<IJSObjectReference>(new JSException("Transient import error"));
                    }

                    return ValueTask.FromResult(mockModule.Object);
                });

            await using TestBaseJsInterop service = new(mockJsRuntime.Object, NavigationManager, new CropperJsInteropOptions());

            // act
            Func<Task> failedAttempt = async () => await service.TryLoadModuleAsync();
            await failedAttempt.Should().ThrowAsync<JSException>();
            await service.TryLoadModuleAsync();

            // assert
            importCalls.Should().Be(2);
        }

        [Fact]
        public async Task TryLoadModuleAsync_Should_Cancel_Single_Waiter_Without_Poisoning_Shared_Load()
        {
            // arrange
            TaskCompletionSource<IJSObjectReference> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
            Mock<IJSObjectReference> mockModule = new();
            Mock<IJSRuntime> mockJsRuntime = new();
            mockJsRuntime
                .Setup(r => r.InvokeAsync<IJSObjectReference>(CropperJsInteropMethods.ImportModule, It.IsAny<CancellationToken>(), It.IsAny<object?[]?>()))
                .Returns(() => new ValueTask<IJSObjectReference>(tcs.Task));

            await using TestBaseJsInterop service = new(mockJsRuntime.Object, NavigationManager, new CropperJsInteropOptions());
            using CancellationTokenSource cts = new();

            // act
            Task canceledWaiter = service.TryLoadModuleAsync(cts.Token);
            Task healthyWaiter = service.TryLoadModuleAsync();

            cts.Cancel();
            Func<Task> awaitCanceled = async () => await canceledWaiter;
            await awaitCanceled.Should().ThrowAsync<OperationCanceledException>();

            tcs.SetResult(mockModule.Object);
            await healthyWaiter;

            // assert
            mockJsRuntime.Verify(
                r => r.InvokeAsync<IJSObjectReference>(CropperJsInteropMethods.ImportModule, It.IsAny<CancellationToken>(), It.IsAny<object?[]?>()),
                Times.Once());
        }

        [Fact]
        public async Task TryLoadModuleAsync_Should_Succeed_With_Cancelable_Token()
        {
            // arrange
            Mock<IJSObjectReference> mockModule = new();
            await using TestBaseJsInterop service = CreateServiceWithModule(mockModule.Object);
            using CancellationTokenSource cts = new();

            // act
            await service.TryLoadModuleAsync(cts.Token);
            await service.TryLoadModuleAsync(cts.Token);

            // assert
            service.IsBlazorServer.Should().BeFalse();
        }

        [Fact]
        public async Task DisposeAsync_Should_Ignore_Teardown_Exceptions()
        {
            // arrange
            Mock<IJSObjectReference> mockDisconnectedModule = new();
            mockDisconnectedModule.Setup(m => m.DisposeAsync()).ThrowsAsync(new JSDisconnectedException("Circuit disconnected"));

            Mock<IJSObjectReference> mockCanceledModule = new();
            mockCanceledModule.Setup(m => m.DisposeAsync()).ThrowsAsync(new TaskCanceledException("Canceled"));

            Mock<IJSObjectReference> mockDisposedModule = new();
            mockDisposedModule.Setup(m => m.DisposeAsync()).ThrowsAsync(new ObjectDisposedException("Module"));

            TestBaseJsInterop disconnectedService = CreateServiceWithModule(mockDisconnectedModule.Object);
            TestBaseJsInterop canceledService = CreateServiceWithModule(mockCanceledModule.Object);
            TestBaseJsInterop disposedService = CreateServiceWithModule(mockDisposedModule.Object);

            // act & assert
            await disconnectedService.TryLoadModuleAsync();
            await canceledService.TryLoadModuleAsync();
            await disposedService.TryLoadModuleAsync();

            Func<Task> actDisconnected = async () => await disconnectedService.DisposeAsync();
            Func<Task> actCanceled = async () => await canceledService.DisposeAsync();
            Func<Task> actDisposed = async () => await disposedService.DisposeAsync();

            await actDisconnected.Should().NotThrowAsync();
            await actCanceled.Should().NotThrowAsync();
            await actDisposed.Should().NotThrowAsync();
        }

        [Fact]
        public async Task DisposeAsync_Should_Dispose_Late_Arriving_Module_When_Disposed_During_InFlight_Import()
        {
            // arrange
            TaskCompletionSource<IJSObjectReference> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
            Mock<IJSObjectReference> mockModule = new();
            mockModule.Setup(m => m.DisposeAsync()).Returns(ValueTask.CompletedTask);

            Mock<IJSRuntime> mockJsRuntime = new();
            mockJsRuntime
                .Setup(r => r.InvokeAsync<IJSObjectReference>(CropperJsInteropMethods.ImportModule, It.IsAny<CancellationToken>(), It.IsAny<object?[]?>()))
                .Returns(() => new ValueTask<IJSObjectReference>(tcs.Task));

            TestBaseJsInterop service = new(mockJsRuntime.Object, NavigationManager, new CropperJsInteropOptions());

            // act
            Task inFlightLoad = service.TryLoadModuleAsync();
            await service.DisposeAsync();
            await service.DisposeAsync();

            tcs.SetResult(mockModule.Object);
            await inFlightLoad;

            // assert
            mockModule.Verify(m => m.DisposeAsync(), Times.Once());
        }

        [Fact]
        public void Constructor_Should_Throw_ArgumentNullException_For_Null_Dependencies()
        {
            Action nullJsRuntime = () => new TestBaseJsInterop(null!, NavigationManager, new CropperJsInteropOptions());
            Action nullNav = () => new TestBaseJsInterop(_testContext.JSInterop.JSRuntime, null!, new CropperJsInteropOptions());
            Action nullOptions = () => new TestBaseJsInterop(_testContext.JSInterop.JSRuntime, NavigationManager, null!);

            nullJsRuntime.Should().Throw<ArgumentNullException>().WithParameterName("jsRuntime");
            nullNav.Should().Throw<ArgumentNullException>().WithParameterName("navigationManager");
            nullOptions.Should().Throw<ArgumentNullException>().WithParameterName("cropperJsInteropOptions");
        }

        [Fact]
        public async Task InvokeModuleVoidAsync_And_InvokeModuleAsync_Should_Load_Module_And_Invoke_Js()
        {
            // arrange
            await using TestBaseJsInterop service = new(_testContext.JSInterop.JSRuntime, NavigationManager, new CropperJsInteropOptions());

            _testContext.JSInterop.SetupModule("http://localhost/_content/Cropper.Blazor/cropperJsInterop.min.js");
            _testContext.JSInterop.SetupVoid("cropper.testVoid", "arg1").SetVoidResult();
            _testContext.JSInterop.Setup<int>("cropper.testResult", 42).SetResult(99);

            // act: first invoke loads module (cold path); second invokes hit warm sync fast-path
            await service.CallInvokeModuleVoidAsync("cropper.testVoid", CancellationToken.None, "arg1");
            await service.CallInvokeModuleVoidAsync("cropper.testVoid", CancellationToken.None, "arg1");
            int firstResult = await service.CallInvokeModuleAsync<int>("cropper.testResult", CancellationToken.None, 42);
            int secondResult = await service.CallInvokeModuleAsync<int>("cropper.testResult", CancellationToken.None, 42);

            // assert
            firstResult.Should().Be(99);
            secondResult.Should().Be(99);
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.ImportModule, 1);
            _testContext.JSInterop.VerifyInvoke("cropper.testVoid", 2);
            _testContext.JSInterop.VerifyInvoke("cropper.testResult", 2);
        }

        [Fact]
        public async Task InvokeModuleAsync_Should_Load_Module_On_Cold_Start()
        {
            // arrange
            await using TestBaseJsInterop service = new(_testContext.JSInterop.JSRuntime, NavigationManager, new CropperJsInteropOptions());

            _testContext.JSInterop.SetupModule("http://localhost/_content/Cropper.Blazor/cropperJsInterop.min.js");
            _testContext.JSInterop.Setup<int>("cropper.coldResult", 7).SetResult(77);

            // act
            int result = await service.CallInvokeModuleAsync<int>("cropper.coldResult", CancellationToken.None, 7);

            // assert
            result.Should().Be(77);
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.ImportModule, 1);
        }

        private TestBaseJsInterop CreateServiceWithModule(IJSObjectReference module)
        {
            Mock<IJSRuntime> mockJsRuntime = new();
            mockJsRuntime
                .Setup(r => r.InvokeAsync<IJSObjectReference>(CropperJsInteropMethods.ImportModule, It.IsAny<CancellationToken>(), It.IsAny<object?[]?>()))
                .ReturnsAsync(module);

            return new TestBaseJsInterop(mockJsRuntime.Object, NavigationManager, new CropperJsInteropOptions());
        }

        private sealed class TestBaseJsInterop : BaseJsInterop
        {
            public TestBaseJsInterop(
                IJSRuntime jsRuntime,
                NavigationManager navigationManager,
                ICropperJsInteropOptions cropperJsInteropOptions) : base(jsRuntime, navigationManager, cropperJsInteropOptions)
            {
            }

            public int? InvokeResolveMaximumReceiveChunkSize(int? maximumReceiveChunkSize = null) =>
                ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            public ValueTask CallInvokeModuleVoidAsync(string identifier, CancellationToken cancellationToken, params object?[] args) =>
                InvokeModuleVoidAsync(identifier, cancellationToken, args);

            public ValueTask<TValue> CallInvokeModuleAsync<TValue>(string identifier, CancellationToken cancellationToken, params object?[] args) =>
                InvokeModuleAsync<TValue>(identifier, cancellationToken, args);
        }

        private sealed class RemoteJSRuntime : IJSRuntime
        {
            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
                throw new NotImplementedException();

            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
                throw new NotImplementedException();
        }
    }
}
