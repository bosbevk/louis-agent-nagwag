using System.Text.Json;
using System.Text.Json.Serialization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Testing.Messages;

namespace Nagwag.Bench.Testing.Evals.Files.Converters;

/// <summary>
/// Reads what a call is given as the plain number or words a test would write in code, so a call from the file and one
/// from code are the same call.
/// </summary>
internal sealed class ArgumentConverter : JsonConverter<object>
{
    /// <summary>
    /// A null is read here too, and refused, where it would otherwise pass for something a call is given.
    /// </summary>
    public override bool HandleNull => true;

    /// <inheritdoc />
    public override object Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.Number when reader.TryGetInt32(out var whole) => whole,
            JsonTokenType.String => reader.GetString()!,
            _ => throw new JsonException(MessageText.Format(EvalFileText.NotAnArgument))
        };

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, value.GetType(), options);
}
