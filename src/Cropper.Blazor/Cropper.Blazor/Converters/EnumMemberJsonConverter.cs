using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Cropper.Blazor.Constants;

namespace Cropper.Blazor.Converters
{
    internal sealed class EnumMemberJsonConverter<TEnum> : JsonConverter<TEnum>
        where TEnum : struct, Enum
    {
        private static readonly IReadOnlyDictionary<TEnum, string> ValuesByEnum = CreateValuesByEnum();
        private static readonly IReadOnlyDictionary<string, TEnum> EnumsByValue = ValuesByEnum.ToDictionary(
            pair => pair.Value,
            pair => pair.Key,
            StringComparer.OrdinalIgnoreCase);

        public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException(
                    string.Format(CultureInfo.InvariantCulture, CropperErrorMessages.UnableToConvertTokenType, reader.TokenType, typeof(TEnum).Name));
            }

            string value = reader.GetString()!;

            if (EnumsByValue.TryGetValue(value, out TEnum enumValue))
            {
                return enumValue;
            }

            throw new JsonException(
                string.Format(CultureInfo.InvariantCulture, CropperErrorMessages.UnableToConvertValue, value, typeof(TEnum).Name));
        }

        public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
        {
            if (!ValuesByEnum.TryGetValue(value, out string? enumValue))
            {
                enumValue = value.ToString();
            }

            writer.WriteStringValue(enumValue);
        }

        private static IReadOnlyDictionary<TEnum, string> CreateValuesByEnum()
        {
            return Enum.GetValues<TEnum>()
                .ToDictionary(
                    value => value,
                    value => typeof(TEnum)
                        .GetField(value.ToString())!
                        .GetCustomAttribute<EnumMemberAttribute>()?
                        .Value ?? value.ToString());
        }
    }
}
