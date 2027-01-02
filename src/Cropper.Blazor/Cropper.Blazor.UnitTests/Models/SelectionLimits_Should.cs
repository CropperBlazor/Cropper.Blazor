using System.Text.Json;
using System.Text.Json.Nodes;
using Cropper.Blazor.Models;
using FluentAssertions;
using Xunit;

namespace Cropper.Blazor.UnitTests.Models
{
    public class SelectionLimits_Should
    {
        [Fact]
        public void Have_Null_Defaults_And_Preserve_Assigned_Properties()
        {
            // arrange & act
            SelectionLimits defaults = new();
            SelectionLimits limits = new()
            {
                MinWidth = 40m,
                MaxWidth = 320m,
                MinHeight = 30m,
                MaxHeight = 240m,
                MinAspectRatio = 0.5m,
                MaxAspectRatio = 2.0m
            };

            // assert
            defaults.MinWidth.Should().BeNull();
            defaults.MaxWidth.Should().BeNull();
            defaults.MinHeight.Should().BeNull();
            defaults.MaxHeight.Should().BeNull();
            defaults.MinAspectRatio.Should().BeNull();
            defaults.MaxAspectRatio.Should().BeNull();

            limits.MinWidth.Should().Be(40m);
            limits.MaxWidth.Should().Be(320m);
            limits.MinHeight.Should().Be(30m);
            limits.MaxHeight.Should().Be(240m);
            limits.MinAspectRatio.Should().Be(0.5m);
            limits.MaxAspectRatio.Should().Be(2.0m);
        }

        [Fact]
        public void Serialize_All_Properties_With_Exact_CamelCase_Names()
        {
            // arrange
            SelectionLimits limits = new()
            {
                MinWidth = 40m,
                MaxWidth = 320m,
                MinHeight = 30m,
                MaxHeight = 240m,
                MinAspectRatio = 0.5m,
                MaxAspectRatio = 2.5m
            };

            // act
            string serialized = JsonSerializer.Serialize(limits);
            JsonObject? parsed = JsonNode.Parse(serialized)?.AsObject();

            // assert
            parsed.Should().NotBeNull();
            parsed!.Count.Should().Be(6);
            parsed["minWidth"]!.GetValue<decimal>().Should().Be(40m);
            parsed["maxWidth"]!.GetValue<decimal>().Should().Be(320m);
            parsed["minHeight"]!.GetValue<decimal>().Should().Be(30m);
            parsed["maxHeight"]!.GetValue<decimal>().Should().Be(240m);
            parsed["minAspectRatio"]!.GetValue<decimal>().Should().Be(0.5m);
            parsed["maxAspectRatio"]!.GetValue<decimal>().Should().Be(2.5m);
        }

        [Fact]
        public void Omit_Null_Properties_When_Serializing()
        {
            // arrange
            SelectionLimits emptyLimits = new();
            SelectionLimits partialLimits = new()
            {
                MinWidth = 64m,
                MaxAspectRatio = 1.75m
            };

            // act
            string emptyJson = JsonSerializer.Serialize(emptyLimits);
            string partialJson = JsonSerializer.Serialize(partialLimits);
            JsonObject? partialParsed = JsonNode.Parse(partialJson)?.AsObject();

            // assert
            emptyJson.Should().Be("{}");
            partialParsed.Should().NotBeNull();
            partialParsed!.Count.Should().Be(2);
            partialParsed.ContainsKey("minWidth").Should().BeTrue();
            partialParsed.ContainsKey("maxAspectRatio").Should().BeTrue();
            partialParsed.ContainsKey("maxWidth").Should().BeFalse();
            partialParsed.ContainsKey("minHeight").Should().BeFalse();
            partialParsed.ContainsKey("maxHeight").Should().BeFalse();
            partialParsed.ContainsKey("minAspectRatio").Should().BeFalse();
        }
    }
}
