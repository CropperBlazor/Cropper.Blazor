using System;
#if NET8_0_OR_GREATER
using System.Collections.Frozen;
#endif
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Cropper.Blazor.Events;

namespace Cropper.Blazor.Converters
{
    internal sealed class ActionEventJsonConverter : JsonConverter<ActionEvent>
    {
        private static readonly IReadOnlyDictionary<string, ActionEvent> ActionEventsByName = CreateActionEventsByName();

        public override ActionEvent Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException($"Unable to convert token type {reader.TokenType} to {nameof(ActionEvent)}.");
            }

            string? value = reader.GetString();

            if (string.IsNullOrEmpty(value))
            {
                return ActionEvent.None;
            }

            if (ActionEventsByName.TryGetValue(value, out ActionEvent mappedActionEvent))
            {
                return mappedActionEvent;
            }

            if (Enum.TryParse(value, ignoreCase: true, out ActionEvent parsedActionEvent))
            {
                return parsedActionEvent;
            }

            throw new JsonException($"Unable to convert value '{value}' to {nameof(ActionEvent)}.");
        }

        public override void Write(Utf8JsonWriter writer, ActionEvent value, JsonSerializerOptions options)
        {
            string action = value switch
            {
                ActionEvent.Crop => "select",
                ActionEvent.Move => "move",
                ActionEvent.Zoom => "scale",
                ActionEvent.E => "e-resize",
                ActionEvent.S => "s-resize",
                ActionEvent.W => "w-resize",
                ActionEvent.N => "n-resize",
                ActionEvent.Ne => "ne-resize",
                ActionEvent.Nw => "nw-resize",
                ActionEvent.Se => "se-resize",
                ActionEvent.Sw => "sw-resize",
                ActionEvent.All => "transform",
                ActionEvent.None => "none",
                _ => "none",
            };

            writer.WriteStringValue(action);
        }

        private static IReadOnlyDictionary<string, ActionEvent> CreateActionEventsByName()
        {
            Dictionary<string, ActionEvent> map = new(StringComparer.Ordinal)
            {
                ["select"] = ActionEvent.Crop,
                ["crop"] = ActionEvent.Crop,
                ["move"] = ActionEvent.Move,
                ["scale"] = ActionEvent.Zoom,
                ["zoom"] = ActionEvent.Zoom,
                ["e-resize"] = ActionEvent.E,
                ["e"] = ActionEvent.E,
                ["s-resize"] = ActionEvent.S,
                ["s"] = ActionEvent.S,
                ["w-resize"] = ActionEvent.W,
                ["w"] = ActionEvent.W,
                ["n-resize"] = ActionEvent.N,
                ["n"] = ActionEvent.N,
                ["ne-resize"] = ActionEvent.Ne,
                ["ne"] = ActionEvent.Ne,
                ["nw-resize"] = ActionEvent.Nw,
                ["nw"] = ActionEvent.Nw,
                ["se-resize"] = ActionEvent.Se,
                ["se"] = ActionEvent.Se,
                ["sw-resize"] = ActionEvent.Sw,
                ["sw"] = ActionEvent.Sw,
                ["transform"] = ActionEvent.All,
                ["all"] = ActionEvent.All,
                ["none"] = ActionEvent.None,
            };

#if NET8_0_OR_GREATER
            return map.ToFrozenDictionary(StringComparer.Ordinal);
#else
            return map;
#endif
        }
    }
}
