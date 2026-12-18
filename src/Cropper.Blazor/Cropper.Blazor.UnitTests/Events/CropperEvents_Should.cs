using System.Text.Json;
using Cropper.Blazor.Events;
using Cropper.Blazor.Events.CropEndEvent;
using Cropper.Blazor.Events.CropMoveEvent;
using Cropper.Blazor.Events.CropStartEvent;
using Cropper.Blazor.Events.ZoomEvent;
using FluentAssertions;
using Xunit;

namespace Cropper.Blazor.UnitTests.Events
{
    public class CropperEvents_Should
    {
        [Fact]
        public void CropEndEvent_Should_Store_OriginalEvent()
        {
            OriginalEvent originalEvent = new() { Type = "pointerup", Button = 0, ClientX = 90, ClientY = 12 };

            CropEndEvent cropEndEvent = new() { OriginalEvent = originalEvent };

            cropEndEvent.OriginalEvent.Should().BeSameAs(originalEvent);
        }

        [Fact]
        public void CropMoveEvent_Should_Store_OriginalEvent()
        {
            OriginalEvent originalEvent = new() { Type = "pointermove", Buttons = 1, PageX = 56, PageY = 78 };

            CropMoveEvent cropMoveEvent = new() { OriginalEvent = originalEvent };

            cropMoveEvent.OriginalEvent.Should().BeSameAs(originalEvent);
        }

        [Fact]
        public void CropStartEvent_Should_Store_OriginalEvent()
        {
            OriginalEvent originalEvent = new() { Type = "pointerdown", ClientX = 12, ClientY = 34, ShiftKey = false };

            CropStartEvent cropStartEvent = new() { OriginalEvent = originalEvent };

            cropStartEvent.OriginalEvent.Should().BeSameAs(originalEvent);
        }

        [Fact]
        public void ZoomEvent_Should_Store_OriginalEvent()
        {
            OriginalEvent originalEvent = new() { Type = "wheel", DeltaY = -120, ClientX = 34, ClientY = 56 };

            ZoomEvent zoomEvent = new() { OriginalEvent = originalEvent };

            zoomEvent.OriginalEvent.Should().BeSameAs(originalEvent);
        }

        [Fact]
        public void CropperCanvasActionEvent_Should_Serialize_And_Store_Center_Coordinates()
        {
            CropperCanvasActionEvent actionEvent = new()
            {
                Action = "scale",
                Scale = 0.25m,
                CenterX = 120.5m,
                CenterY = 80.25m
            };

            string json = JsonSerializer.Serialize(actionEvent);
            CropperCanvasActionEvent? deserialized = JsonSerializer.Deserialize<CropperCanvasActionEvent>(json);

            json.Should().Contain("\"centerX\":120.5");
            json.Should().Contain("\"centerY\":80.25");
            deserialized.Should().NotBeNull();
            deserialized!.CenterX.Should().Be(120.5m);
            deserialized.CenterY.Should().Be(80.25m);
        }
    }
}

