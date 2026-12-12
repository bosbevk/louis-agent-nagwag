using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nagwag.Devices.Contract.Time;

/// <summary>
/// Writes a time on our wires as UTC with a Z, and reads back only a time written that way. A time with any other
/// offset, or none, is refused.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0046-dates-are-utc.md">the framework's ADR 0046: dates are UTC</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
public sealed class UtcTimeConverter : JsonConverter<DateTimeOffset>
{
    /// <summary>Gives back the time only when the text is a string ending in Z.</summary>
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // The reader gives Kind Utc only for a Z; any other offset comes back Local, and none comes back Unspecified.
        if (reader.TokenType != JsonTokenType.String || !reader.TryGetDateTime(out var time) ||
            time.Kind != DateTimeKind.Utc)
            throw new JsonException();

        return new DateTimeOffset(time);
    }

    /// <summary>Writes the same instant in UTC, with a Z.</summary>
    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options)
    {
        // A UTC DateTime is written with a Z.
        writer.WriteStringValue(value.UtcDateTime);
    }
}
