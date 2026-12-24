using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    internal sealed class CropperActiveEvents
    {
        [JsonPropertyName("ready")]
        public bool Ready { get; set; }

        [JsonPropertyName("cropStart")]
        public bool CropStart { get; set; }

        [JsonPropertyName("cropMove")]
        public bool CropMove { get; set; }

        [JsonPropertyName("cropEnd")]
        public bool CropEnd { get; set; }

        [JsonPropertyName("crop")]
        public bool Crop { get; set; }

        [JsonPropertyName("zoom")]
        public bool Zoom { get; set; }
    }
}
