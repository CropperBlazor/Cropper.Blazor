using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cropper.Blazor.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Xunit;

namespace Cropper.Blazor.UnitTests.Models
{
    public class Options_Should
    {
        private readonly Options _options;
        private readonly InternalJSRuntime _internalJSRuntime;

        public class InternalJSRuntime : JSRuntime
        {
            protected override void BeginInvokeJS(long taskId, string identifier, string? argsJson, JSCallResultType resultType, long targetInstanceId)
            {
                throw new NotImplementedException();
            }

            protected override void EndInvokeDotNet(DotNetInvocationInfo invocationInfo, in DotNetInvocationResult invocationResult)
            {
                throw new NotImplementedException();
            }

            public JsonSerializerOptions GetJsonSerializerOptions => JsonSerializerOptions;
        }

        public class CustomElementReferenceContext : ElementReferenceContext
        {

        }

        public Options_Should()
        {
            _options = new();
            _internalJSRuntime = new();
        }

        [Theory, MemberData(nameof(TestData_Setup_Options_Preview))]
        public void Verify_Setup_Options_Preview(object? preview, string expectedObject)
        {
            // arrange
            _options.Preview = preview;

            // act
            string resultObj = JsonSerializer.Serialize(
                _options,
                _internalJSRuntime.GetJsonSerializerOptions);

            // assert
            _options.Preview.Should().BeEquivalentTo(preview);

            JsonNode.DeepEquals(JsonNode.Parse(resultObj), JsonNode.Parse(expectedObject))
                .Should()
                .BeTrue();
        }

        [Theory, MemberData(nameof(TestData_Throw_ArgumentException_When_Setup_Options_Preview))]
        public void Throw_ArgumentException_When_Setup_Options_Preview(object? preview, string expectedMessage)
        {
            // arrange
            Action act = () => _options.Preview = preview;

            // act & assert
            act
                .Should()
                .Throw<ArgumentException>()
                .WithMessage(expectedMessage);
        }

        [Fact]
        public void Verify_Serialize_V2_Element_Options()
        {
            // arrange
            _options.Responsive = false;
            _options.CanvasOptions = new CanvasElementOptions
            {
                Hidden = true,
                ThemeColor = "#ff0000",
                ShadowRootMode = "open"
            };
            _options.ImageOptions = new ImageElementOptions
            {
                Hidden = true,
                InitialFit = CropperImageFit.Cover,
                MinFit = CropperImageFit.Contain,
                MaxFit = CropperImageFit.Fill,
                MinInset = "10px",
                MaxInset = "20%",
                ZoomAroundCenter = true,
                Alt = "Updated v2 alt",
                CrossOrigin = "anonymous",
                Loading = "lazy",
                Decoding = "async",
                FetchPriority = "high",
                ReferrerPolicy = "no-referrer",
                SrcSet = "a.jpg 1x, b.jpg 2x",
                Sizes = "100vw",
                ThemeColor = "#123456",
                ShadowRootMode = "open"
            };
            _options.ShadeOptions = new ShadeElementOptions
            {
                BorderRadius = "16px",
                ShadowRootMode = "open"
            };
            _options.SelectionOptions = new SelectionElementOptions
            {
                Active = true,
                BorderRadius = "50%",
                Linked = true,
                MinInset = "8px",
                MaxInset = "15%",
                ResizeAroundCenter = true,
                ZoomAroundCenter = true,
                ThemeColor = "#654321",
                ShadowRootMode = "open"
            };
            _options.GridOptions = new GridElementOptions
            {
                Hidden = true,
                Rows = 5,
                Columns = 4,
                Bordered = false,
                Covered = false,
                ThemeColor = "#00ff00",
                ShadowRootMode = "open"
            };
            _options.CrosshairOptions = new CrosshairElementOptions
            {
                Hidden = true,
                Centered = false,
                ThemeColor = "#0000ff",
                ShadowRootMode = "open"
            };
            _options.MoveHandleOptions = new HandleElementOptions
            {
                Hidden = true,
                ThemeColor = "#ff00ff",
                ShadowRootMode = "open"
            };
            _options.ResizeHandleOptions = new ResizeHandleElementOptions
            {
                Hidden = true,
                Plain = true,
                ThemeColor = "#00ffff",
                ShadowRootMode = "open"
            };
            _options.Template = "<cropper-canvas><cropper-image></cropper-image></cropper-canvas>";

            // act
            string resultObj = JsonSerializer.Serialize(
                _options,
                _internalJSRuntime.GetJsonSerializerOptions);

            // assert
            _options.Responsive.Should().BeFalse();
            resultObj.Should().Contain("\"responsive\":false");
            resultObj.Should().Contain("\"canvasOptions\":{");
            resultObj.Should().Contain("\"hidden\":true");
            resultObj.Should().Contain("\"themeColor\":\"#ff0000\"");
            resultObj.Should().Contain("\"shadowRootMode\":\"open\"");
            resultObj.Should().Contain("\"imageOptions\":{");
            resultObj.Should().Contain("\"initialFit\":\"cover\"");
            resultObj.Should().Contain("\"minFit\":\"contain\"");
            resultObj.Should().Contain("\"maxFit\":\"fill\"");
            resultObj.Should().Contain("\"minInset\":\"10px\"");
            resultObj.Should().Contain("\"maxInset\":\"20%\"");
            resultObj.Should().Contain("\"zoomAroundCenter\":true");
            resultObj.Should().Contain("\"alt\":\"Updated v2 alt\"");
            resultObj.Should().Contain("\"crossOrigin\":\"anonymous\"");
            resultObj.Should().Contain("\"loading\":\"lazy\"");
            resultObj.Should().Contain("\"decoding\":\"async\"");
            resultObj.Should().Contain("\"fetchPriority\":\"high\"");
            resultObj.Should().Contain("\"referrerPolicy\":\"no-referrer\"");
            resultObj.Should().Contain("\"srcSet\":\"a.jpg 1x, b.jpg 2x\"");
            resultObj.Should().Contain("\"sizes\":\"100vw\"");
            resultObj.Should().Contain("\"themeColor\":\"#123456\"");
            resultObj.Should().Contain("\"shadeOptions\":{");
            resultObj.Should().Contain("\"borderRadius\":\"16px\"");
            resultObj.Should().Contain("\"selectionOptions\":{");
            resultObj.Should().Contain("\"active\":true");
            resultObj.Should().Contain("\"borderRadius\":\"50%\"");
            resultObj.Should().Contain("\"linked\":true");
            resultObj.Should().Contain("\"resizeAroundCenter\":true");
            resultObj.Should().Contain("\"themeColor\":\"#654321\"");
            resultObj.Should().Contain("\"gridOptions\":{");
            resultObj.Should().Contain("\"rows\":5");
            resultObj.Should().Contain("\"columns\":4");
            resultObj.Should().Contain("\"bordered\":false");
            resultObj.Should().Contain("\"covered\":false");
            resultObj.Should().Contain("\"crosshairOptions\":{");
            resultObj.Should().Contain("\"centered\":false");
            resultObj.Should().Contain("\"moveHandleOptions\":{");
            resultObj.Should().Contain("\"themeColor\":\"#ff00ff\"");
            resultObj.Should().Contain("\"resizeHandleOptions\":{");
            resultObj.Should().Contain("\"plain\":true");
            resultObj.Should().Contain("\"themeColor\":\"#00ffff\"");
            resultObj.Should().Contain("\"template\":\"");
        }

        [Fact]
        public void Verify_Serialize_ViewerElementOptions()
        {
            // arrange
            ViewerElementOptions viewerOptions = new()
            {
                Resize = CropperViewerResize.Horizontal,
                Slottable = true,
                ThemeColor = "#39f",
                Hidden = true,
                ShadowRootMode = "closed"
            };

            // act
            string serialized = JsonSerializer.Serialize(
                viewerOptions,
                _internalJSRuntime.GetJsonSerializerOptions);

            // assert
            serialized.Should().Contain("\"resize\":\"horizontal\"");
            serialized.Should().Contain("\"slottable\":true");
            serialized.Should().Contain("\"themeColor\":\"#39f\"");
            serialized.Should().Contain("\"hidden\":true");
            serialized.Should().Contain("\"shadowRootMode\":\"closed\"");
        }

        [Fact]
        public void Verify_Serialize_And_Clone_ActiveEvents()
        {
            // arrange
            _options.ActiveEvents = new CropperActiveEvents
            {
                Ready = true,
                CropStart = false,
                CropMove = true,
                CropEnd = false,
                Crop = true,
                Zoom = false
            };

            // act
            Options cloned = _options.Clone();
            string serialized = JsonSerializer.Serialize(
                cloned,
                _internalJSRuntime.GetJsonSerializerOptions);

            // assert
            cloned.ActiveEvents.Should().NotBeNull();
            cloned.ActiveEvents!.Ready.Should().BeTrue();
            cloned.ActiveEvents.CropStart.Should().BeFalse();
            cloned.ActiveEvents.CropMove.Should().BeTrue();
            cloned.ActiveEvents.CropEnd.Should().BeFalse();
            cloned.ActiveEvents.Crop.Should().BeTrue();
            cloned.ActiveEvents.Zoom.Should().BeFalse();
            serialized.Should().NotContain("\"activeEvents\"");
        }

        public static IEnumerable<object[]> TestData_Setup_Options_Preview()
        {
            yield return WrapArgs(
                null,
                GetExpectedSerializedOptions());

            yield return WrapArgs(
                ".testClass",
                "{\"preview\":\".testClass\"," + GetExpectedSerializedOptions()[1..]);

            yield return WrapArgs(
                new ElementReference("ElementReferenceId"),
                "{\"preview\":{\"id\":\"ElementReferenceId\",\"context\":null}," + GetExpectedSerializedOptions()[1..]);

            yield return WrapArgs(
                new ElementReference("ElementReferenceId", new CustomElementReferenceContext()),
                "{\"preview\":{\"id\":\"ElementReferenceId\",\"context\":{}}," + GetExpectedSerializedOptions()[1..]);

            yield return WrapArgs(
                new ElementReference[]
                {
                    new ElementReference("ElementReferenceId"),
                    new ElementReference("ElementReferenceId", new CustomElementReferenceContext())
                },
                "{\"preview\":[{\"id\":\"ElementReferenceId\",\"context\":null},{\"id\":\"ElementReferenceId\",\"context\":{}}]," + GetExpectedSerializedOptions()[1..]);

            static object[] WrapArgs(
                object? preview,
                string expectedObject)
                    => new object[]
                    {
                        preview!,
                        expectedObject
                    };
        }

        private static string GetExpectedSerializedOptions()
            => "{\"autoCrop\":true,\"autoCropArea\":0.5,\"background\":true,\"center\":true,\"cropBoxMovable\":true,\"cropBoxResizable\":true,\"dragMode\":\"crop\",\"guides\":true,\"highlight\":true,\"minCanvasHeight\":0,\"minCanvasWidth\":0,\"minCropBoxHeight\":0,\"minCropBoxWidth\":0,\"modal\":true,\"movable\":true,\"rotatable\":true,\"scalable\":true,\"wheelZoomRatio\":0.1,\"zoomOnTouch\":true,\"zoomOnWheel\":true,\"zoomable\":false,\"moveHandleAction\":\"move\",\"handlePlain\":true,\"correlationId\":\"Cropper.Blazor\"}";

        public static IEnumerable<object[]> TestData_Throw_ArgumentException_When_Setup_Options_Preview()
        {
            yield return WrapArgs(
                Array.Empty<ElementReference>(),
                "'Preview' should be not an empty collection of ElementReference.");

            yield return WrapArgs(
                new ElementReference(),
                "'Preview' must not contain an empty Reference element.");

            yield return WrapArgs(
                new ElementReference[]
                {
                    new ElementReference(),
                    new ElementReference("ElementReferenceId"),
                    new ElementReference("ElementReferenceId", new CustomElementReferenceContext())
                },
                "'Preview' must not contain an empty Reference element in the ElementReference collection.");

            yield return WrapArgs(
                "",
                "'Preview' should be not an empty or include white spaces in the string.");

            yield return WrapArgs(
                " ",
                "'Preview' should be not an empty or include white spaces in the string.");

            yield return WrapArgs(
                new object(),
                "'Preview' is only available for string, ElementReference, IEnumerable<ElementReference> types, but found 'System.Object' type.");

            yield return WrapArgs(
                new CustomElementReferenceContext(),
                "'Preview' is only available for string, ElementReference, IEnumerable<ElementReference> types, but found 'Cropper.Blazor.UnitTests.Models.Options_Should+CustomElementReferenceContext' type.");

            static object[] WrapArgs(
                object? preview,
                string expectedMessage)
                    => new object[]
                    {
                        preview!,
                        expectedMessage
                    };
        }
    }
}
