using System;
using System.Threading.Tasks;
using Bunit;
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
                "cropper.getData",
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
                "cropper.getImageData",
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
                "cropper.move",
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
                "cropper.moveTo",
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
                "cropper.replace",
                () => _cropperJsInterop.ReplaceAsync(cropperComponentId, url).AsTask(),
                cropperComponentId,
                url);
        }

        [Fact]
        public async Task Verify_ResetAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.reset",
                () => _cropperJsInterop.ResetAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_RotateAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal degree = _faker.Random.Decimal();

            await SetupVoidAndVerifyAsync(
                "cropper.rotate",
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
                "cropper.rotateTo",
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
                "cropper.scale",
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
                "cropper.scaleX",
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
                "cropper.scaleY",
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
                "cropper.setAspectRatio",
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
                "cropper.setCanvasData",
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
                "cropper.setCropBoxData",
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
                "cropper.setData",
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
                "cropper.setDragMode",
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
                "cropper.createSelection",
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
                "cropper.removeSelectionByIndex",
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
                "cropper.changeSelectionByIndex",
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
                "cropper.setSelectionShapeByIndex",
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
                "cropper.getSelectionCount",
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
                "cropper.zoom",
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
                "cropper.zoomTo",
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

            _testContext.JSInterop.VerifyInvoke("import", 1);
        }
    }
}
