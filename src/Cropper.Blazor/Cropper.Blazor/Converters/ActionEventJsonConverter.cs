using System;
#if NET8_0_OR_GREATER
using System.Collections.Frozen;
#endif
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Events;

namespace Cropper.Blazor.Converters
{
    internal sealed class ActionEventJsonConverter : JsonConverter<ActionEvent>
    {
        private const string SelectAction = "select";
        private const string CropAction = "crop";
        private const string MoveAction = "move";
        private const string ScaleAction = "scale";
        private const string ZoomAction = "zoom";
        private const string RotateAction = "rotate";
        private const string EastResizeAction = "e-resize";
        private const string EastAction = "e";
        private const string SouthResizeAction = "s-resize";
        private const string SouthAction = "s";
        private const string WestResizeAction = "w-resize";
        private const string WestAction = "w";
        private const string NorthResizeAction = "n-resize";
        private const string NorthAction = "n";
        private const string NorthEastResizeAction = "ne-resize";
        private const string NorthEastAction = "ne";
        private const string NorthWestResizeAction = "nw-resize";
        private const string NorthWestAction = "nw";
        private const string SouthEastResizeAction = "se-resize";
        private const string SouthEastAction = "se";
        private const string SouthWestResizeAction = "sw-resize";
        private const string SouthWestAction = "sw";
        private const string TransformAction = "transform";
        private const string AllAction = "all";
        private const string NoneAction = "none";

        private static readonly IReadOnlyDictionary<string, ActionEvent> ActionEventsByName = CreateActionEventsByName();

        public override ActionEvent Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException(
                    string.Format(CultureInfo.InvariantCulture, CropperErrorMessages.UnableToConvertTokenType, reader.TokenType, nameof(ActionEvent)));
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

            throw new JsonException(
                string.Format(CultureInfo.InvariantCulture, CropperErrorMessages.UnableToConvertValue, value, nameof(ActionEvent)));
        }

        public override void Write(Utf8JsonWriter writer, ActionEvent value, JsonSerializerOptions options)
        {
            string action = value switch
            {
                ActionEvent.Crop => SelectAction,
                ActionEvent.Move => MoveAction,
                ActionEvent.Zoom => ScaleAction,
                ActionEvent.Rotate => RotateAction,
                ActionEvent.E => EastResizeAction,
                ActionEvent.S => SouthResizeAction,
                ActionEvent.W => WestResizeAction,
                ActionEvent.N => NorthResizeAction,
                ActionEvent.Ne => NorthEastResizeAction,
                ActionEvent.Nw => NorthWestResizeAction,
                ActionEvent.Se => SouthEastResizeAction,
                ActionEvent.Sw => SouthWestResizeAction,
                ActionEvent.All => TransformAction,
                ActionEvent.None => NoneAction,
                _ => NoneAction,
            };

            writer.WriteStringValue(action);
        }

        private static IReadOnlyDictionary<string, ActionEvent> CreateActionEventsByName()
        {
            Dictionary<string, ActionEvent> map = new(StringComparer.Ordinal)
            {
                [SelectAction] = ActionEvent.Crop,
                [CropAction] = ActionEvent.Crop,
                [MoveAction] = ActionEvent.Move,
                [ScaleAction] = ActionEvent.Zoom,
                [ZoomAction] = ActionEvent.Zoom,
                [RotateAction] = ActionEvent.Rotate,
                [EastResizeAction] = ActionEvent.E,
                [EastAction] = ActionEvent.E,
                [SouthResizeAction] = ActionEvent.S,
                [SouthAction] = ActionEvent.S,
                [WestResizeAction] = ActionEvent.W,
                [WestAction] = ActionEvent.W,
                [NorthResizeAction] = ActionEvent.N,
                [NorthAction] = ActionEvent.N,
                [NorthEastResizeAction] = ActionEvent.Ne,
                [NorthEastAction] = ActionEvent.Ne,
                [NorthWestResizeAction] = ActionEvent.Nw,
                [NorthWestAction] = ActionEvent.Nw,
                [SouthEastResizeAction] = ActionEvent.Se,
                [SouthEastAction] = ActionEvent.Se,
                [SouthWestResizeAction] = ActionEvent.Sw,
                [SouthWestAction] = ActionEvent.Sw,
                [TransformAction] = ActionEvent.All,
                [AllAction] = ActionEvent.All,
                [NoneAction] = ActionEvent.None,
            };

#if NET8_0_OR_GREATER
            return map.ToFrozenDictionary(StringComparer.Ordinal);
#else
            return map;
#endif
        }
    }
}
