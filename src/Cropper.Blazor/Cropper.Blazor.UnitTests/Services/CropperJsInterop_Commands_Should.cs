using System;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Services;
using FluentAssertions;
using Xunit;

namespace Cropper.Blazor.UnitTests.Services
{
    public class CropperJsInterop_Commands_Should : CropperJsInteropTestBase
    {
        [Fact]
        public async Task Verify_GetDataAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            CropperData expectedCropperData = new();
            bool rounded = _faker.Random.Bool();

            CropperData actual = await SetupResultAndVerifyAsync(
                CropperJsInteropMethods.GetData,
                expectedCropperData,
                () => _cropperJsInterop.GetDataAsync(cropperComponentId, rounded).AsTask(),
                cropperComponentId,
                rounded);

            actual.Should().BeEquivalentTo(expectedCropperData);
        }

        [Fact]
        public async Task Verify_GetImageDataAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            ImageData expectedImageData = new();

            ImageData actual = await SetupResultAndVerifyAsync(
                CropperJsInteropMethods.GetImageData,
                expectedImageData,
                () => _cropperJsInterop.GetImageDataAsync(cropperComponentId).AsTask(),
                cropperComponentId);

            actual.Should().BeEquivalentTo(expectedImageData);
        }

        [Fact]
        public async Task Verify_MoveAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal offsetX = _faker.Random.Decimal();
            decimal? offsetY = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Move,
                () => _cropperJsInterop.MoveAsync(cropperComponentId, offsetX, offsetY).AsTask(),
                cropperComponentId,
                offsetX,
                offsetY);
        }

        [Fact]
        public async Task Verify_MoveToAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal x = _faker.Random.Decimal();
            decimal? y = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.MoveTo,
                () => _cropperJsInterop.MoveToAsync(cropperComponentId, x, y).AsTask(),
                cropperComponentId,
                x,
                y);
        }

        [Fact]
        public async Task Verify_ReplaceAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            string url = _faker.Random.String();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Replace,
                () => _cropperJsInterop.ReplaceAsync(cropperComponentId, url).AsTask(),
                cropperComponentId,
                url);
        }

        [Fact]
        public async Task Verify_ResetAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Reset,
                () => _cropperJsInterop.ResetAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_RotateAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal degree = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Rotate,
                () => _cropperJsInterop.RotateAsync(cropperComponentId, degree).AsTask(),
                cropperComponentId,
                degree);
        }

        [Fact]
        public async Task Verify_RotateToAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal degree = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.RotateTo,
                () => _cropperJsInterop.RotateToAsync(cropperComponentId, degree).AsTask(),
                cropperComponentId,
                degree);
        }

        [Fact]
        public async Task Verify_ScaleAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal scaleX = _faker.Random.Decimal();
            decimal scaleY = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Scale,
                () => _cropperJsInterop.ScaleAsync(cropperComponentId, scaleX, scaleY).AsTask(),
                cropperComponentId,
                scaleX,
                scaleY);
        }

        [Fact]
        public async Task Verify_ScaleXAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal scaleX = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ScaleX,
                () => _cropperJsInterop.ScaleXAsync(cropperComponentId, scaleX).AsTask(),
                cropperComponentId,
                scaleX);
        }

        [Fact]
        public async Task Verify_ScaleYAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal scaleY = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ScaleY,
                () => _cropperJsInterop.ScaleYAsync(cropperComponentId, scaleY).AsTask(),
                cropperComponentId,
                scaleY);
        }

        [Fact]
        public async Task Verify_SetAspectRatioAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal aspectRatio = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetAspectRatio,
                () => _cropperJsInterop.SetAspectRatioAsync(cropperComponentId, aspectRatio).AsTask(),
                cropperComponentId,
                aspectRatio);
        }

        [Fact]
        public async Task Verify_SetCanvasDataAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            SetCanvasDataOptions options = new();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetCanvasData,
                () => _cropperJsInterop.SetCanvasDataAsync(cropperComponentId, options).AsTask(),
                cropperComponentId,
                options);
        }

        [Fact]
        public async Task Verify_SetCropBoxDataAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            SetCropBoxDataOptions options = new();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetCropBoxData,
                () => _cropperJsInterop.SetCropBoxDataAsync(cropperComponentId, options).AsTask(),
                cropperComponentId,
                options);
        }

        [Fact]
        public async Task Verify_SetDataAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            SetDataOptions options = new();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetData,
                () => _cropperJsInterop.SetDataAsync(cropperComponentId, options).AsTask(),
                cropperComponentId,
                options);
        }

        [Fact]
        public async Task Verify_SetDragModeAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            DragMode dragMode = _faker.Random.Enum<DragMode>();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetDragMode,
                () => _cropperJsInterop.SetDragModeAsync(cropperComponentId, dragMode).AsTask(),
                cropperComponentId,
                dragMode.ToEnumString());
        }

        [Fact]
        public async Task Verify_CreateSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal x = _faker.Random.Decimal();
            decimal y = _faker.Random.Decimal();
            decimal width = _faker.Random.Decimal();
            decimal height = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.CreateSelection,
                () => _cropperJsInterop.CreateSelectionAsync(cropperComponentId, x, y, width, height).AsTask(),
                cropperComponentId,
                x,
                y,
                width,
                height);
        }

        [Fact]
        public async Task Verify_RemoveSelectionByIndexAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            int selectionIndex = _faker.Random.Int(0, 3);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.RemoveSelectionByIndex,
                () => _cropperJsInterop.RemoveSelectionByIndexAsync(cropperComponentId, selectionIndex).AsTask(),
                cropperComponentId,
                selectionIndex);
        }

        [Fact]
        public async Task Verify_ChangeSelectionByIndexAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            int selectionIndex = _faker.Random.Int(0, 3);
            decimal x = _faker.Random.Decimal();
            decimal y = _faker.Random.Decimal();
            decimal width = _faker.Random.Decimal();
            decimal height = _faker.Random.Decimal();
            decimal aspectRatio = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ChangeSelectionByIndex,
                () => _cropperJsInterop.ChangeSelectionByIndexAsync(cropperComponentId, selectionIndex, x, y, width, height, aspectRatio).AsTask(),
                cropperComponentId,
                selectionIndex,
                x,
                y,
                width,
                height,
                aspectRatio);
        }

        [Fact]
        public async Task Verify_SetSelectionShapeByIndexAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            int selectionIndex = _faker.Random.Int(0, 3);
            const string shape = "circle";

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetSelectionShapeByIndex,
                () => _cropperJsInterop.SetSelectionShapeByIndexAsync(cropperComponentId, selectionIndex, shape).AsTask(),
                cropperComponentId,
                selectionIndex,
                shape);
        }

        [Fact]
        public async Task Verify_GetSelectionCountAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            int result = await SetupResultAndVerifyAsync(
                CropperJsInteropMethods.GetSelectionCount,
                3,
                () => _cropperJsInterop.GetSelectionCountAsync(cropperComponentId).AsTask(),
                cropperComponentId);

            result.Should().Be(3);
        }

        [Fact]
        public async Task Verify_ZoomAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal ratio = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Zoom,
                () => _cropperJsInterop.ZoomAsync(cropperComponentId, ratio).AsTask(),
                cropperComponentId,
                ratio);
        }

        [Fact]
        public async Task Verify_ZoomToAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal ratio = _faker.Random.Decimal();
            decimal pivotX = _faker.Random.Decimal();
            decimal pivotY = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ZoomTo,
                () => _cropperJsInterop.ZoomToAsync(cropperComponentId, ratio, pivotX, pivotY).AsTask(),
                cropperComponentId,
                ratio,
                pivotX,
                pivotY);
        }

        [Fact]
        public async Task Verify_DisposeAsync()
        {
            CropperJsInterop cropperJsInterop = new(_testContext.JSInterop.JSRuntime, NavigationManager, new CropperJsInteropOptions());
            SetupCropperModule();

            await cropperJsInterop.TryLoadModuleAsync();
            await cropperJsInterop.DisposeAsync();

            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.ImportModule, 1);
        }
    }
}
