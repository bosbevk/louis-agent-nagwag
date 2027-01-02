using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nagwag.Devices.Contract.Kept;

/// <summary>
/// The name one start of the Eye's service goes by, drawn at random, so a reader who sees another one knows that the
/// Eye was started again.
/// </summary>
/// <remarks>
/// An epoch id. Each start counts its photos from 1 beside a name of its own, so nothing has to be saved for a number
/// never to come twice, and no power cut can bring an old count back.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
[JsonConverter(typeof(TextConverter))]
public readonly record struct StartName
{
    private readonly Guid _value;

    /// <summary>A name of this Guid; only New makes one.</summary>
    private StartName(Guid value) => _value = value;

    /// <summary>Whether this is a name a start drew, never a default one.</summary>
    public bool IsValid => _value != Guid.Empty;

    /// <summary>A new start's name.</summary>
    public static StartName New() => new(Guid.NewGuid());

    /// <summary>Reads a name from its Guid's text with its dashes. An empty one is none.</summary>
    public static bool TryParse(string text, out StartName name)
    {
        var isOne = Guid.TryParseExact(text, "D", out var value) && value != Guid.Empty;
        name = isOne ? new StartName(value) : default;
        return isOne;
    }

    /// <summary>The name as a Guid's text, for an address or a log line.</summary>
    public override string ToString() => _value.ToString();

    /// <summary>Sends a name as its Guid's text, and reads back only such a text. An empty one is refused.</summary>
    private sealed class TextConverter : JsonConverter<StartName>
    {
        /// <summary>Gives back the name only when the text is a Guid with its dashes, and not the empty one.</summary>
        public override StartName Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            // The reader throws an error of another kind when it is asked for a Guid where no text stands.
            if (reader.TokenType != JsonTokenType.String || !reader.TryGetGuid(out var value) || value == Guid.Empty)
                throw new JsonException();

            return new StartName(value);
        }

        /// <summary>Writes the name's text.</summary>
        public override void Write(Utf8JsonWriter writer, StartName value, JsonSerializerOptions options)
        {
            if (!value.IsValid)
                throw new JsonException();

            writer.WriteStringValue(value._value);
        }
    }
}
