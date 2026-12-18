using System;
using System.Runtime.Serialization;
using System.Text.Json;
using Cropper.Blazor.Converters;
using FluentAssertions;
using Xunit;

namespace Cropper.Blazor.UnitTests.Converters
{
    public class EnumMemberJsonConverter_Should
    {
        public enum SampleEnum
        {
            [EnumMember(Value = "custom-first")]
            First = 0,

            Second = 1,
        }

        private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

        private static JsonSerializerOptions CreateSerializerOptions()
        {
            JsonSerializerOptions options = new();
            options.Converters.Add(new EnumMemberJsonConverter<SampleEnum>());
            return options;
        }

        [Theory]
        [InlineData("\"custom-first\"", SampleEnum.First)]
        [InlineData("\"CUSTOM-FIRST\"", SampleEnum.First)]
        [InlineData("\"Second\"", SampleEnum.Second)]
        [InlineData("\"second\"", SampleEnum.Second)]
        public void Deserialize_EnumMember_And_Plain_Values_CaseInsensitively(string json, SampleEnum expected)
        {
            // act
            SampleEnum result = JsonSerializer.Deserialize<SampleEnum>(json, SerializerOptions);

            // assert
            result.Should().Be(expected);
        }

        [Theory]
        [InlineData("123")]
        [InlineData("null")]
        [InlineData("true")]
        [InlineData("\"unknown-value\"")]
        public void Throw_JsonException_On_Invalid_Token_Or_Unknown_String(string json)
        {
            // act
            Action act = () => JsonSerializer.Deserialize<SampleEnum>(json, SerializerOptions);

            // assert
            act.Should().Throw<JsonException>();
        }

        [Theory]
        [InlineData(SampleEnum.First, "\"custom-first\"")]
        [InlineData(SampleEnum.Second, "\"Second\"")]
        [InlineData((SampleEnum)999, "\"999\"")]
        public void Serialize_EnumMember_Plain_And_Undefined_Values(SampleEnum value, string expectedJson)
        {
            // act
            string json = JsonSerializer.Serialize(value, SerializerOptions);

            // assert
            json.Should().Be(expectedJson);
        }
    }
}
