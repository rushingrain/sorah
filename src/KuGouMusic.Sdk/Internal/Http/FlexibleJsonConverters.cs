using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KuGouMusic.Sdk.Internal.Http;

internal sealed class FlexibleInt32Converter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Number:
                if (reader.TryGetInt32(out int intValue))
                {
                    return intValue;
                }

                if (reader.TryGetInt64(out long longValue))
                {
                    return (int)Math.Clamp(longValue, int.MinValue, int.MaxValue);
                }

                if (reader.TryGetDouble(out double doubleValue))
                {
                    return (int)Math.Clamp(doubleValue, int.MinValue, int.MaxValue);
                }

                return 0;

            case JsonTokenType.String:
                string? text = reader.GetString();
                if (string.IsNullOrWhiteSpace(text))
                {
                    return 0;
                }

                if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedInt))
                {
                    return parsedInt;
                }

                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedDouble))
                {
                    return (int)Math.Clamp(parsedDouble, int.MinValue, int.MaxValue);
                }

                return 0;

            case JsonTokenType.True:
                return 1;

            case JsonTokenType.False:
            case JsonTokenType.Null:
                return 0;

            default:
                reader.Skip();
                return 0;
        }
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }
}

internal sealed class FlexibleInt64Converter : JsonConverter<long>
{
    public override long Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Number:
                if (reader.TryGetInt64(out long longValue))
                {
                    return longValue;
                }

                if (reader.TryGetDouble(out double doubleValue))
                {
                    return (long)Math.Clamp(doubleValue, long.MinValue, long.MaxValue);
                }

                return 0;

            case JsonTokenType.String:
                string? text = reader.GetString();
                if (string.IsNullOrWhiteSpace(text))
                {
                    return 0;
                }

                if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsedLong))
                {
                    return parsedLong;
                }

                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedDouble))
                {
                    return (long)Math.Clamp(parsedDouble, long.MinValue, long.MaxValue);
                }

                return 0;

            case JsonTokenType.True:
                return 1;

            case JsonTokenType.False:
            case JsonTokenType.Null:
                return 0;

            default:
                reader.Skip();
                return 0;
        }
    }

    public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }
}

internal sealed class FlexibleJsonElementListConverter : JsonConverter<IReadOnlyList<JsonElement>>
{
    public override IReadOnlyList<JsonElement> Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.StartArray)
        {
            var items = new List<JsonElement>();
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndArray)
                {
                    break;
                }

                items.Add(JsonElement.ParseValue(ref reader));
            }

            return items;
        }

        if (reader.TokenType == JsonTokenType.Null)
        {
            return [];
        }

        reader.Skip();
        return [];
    }

    public override void Write(
        Utf8JsonWriter writer,
        IReadOnlyList<JsonElement> value,
        JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (JsonElement item in value)
        {
            item.WriteTo(writer);
        }

        writer.WriteEndArray();
    }
}
