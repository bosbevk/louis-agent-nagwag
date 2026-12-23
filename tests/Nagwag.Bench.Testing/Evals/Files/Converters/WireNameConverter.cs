using System.Text.Json;
using System.Text.Json.Serialization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Testing.Messages;
using Nagwag.Bench.Testing.Messages.Holes.Files;

namespace Nagwag.Bench.Testing.Evals.Files.Converters;

/// <summary>
/// Reads a choice by the exact name it travels under, and refuses any other word with the names there are.
/// </summary>
/// <param name="choices">The choices the file may hold.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md">the framework's ADR 0043: repeated names are enums</seealso>
internal sealed class WireNameConverter<T>(IReadOnlyList<T> choices) : JsonConverter<T> where T : struct, Enum
{
    /// <summary>One that reads every choice there is.</summary>
    public WireNameConverter() : this(Enum.GetValues<T>())
    {
    }

    /// <inheritdoc />
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var word = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
        foreach (var choice in choices)
            if (choice.Wire() == word)
                return choice;

        var unknown = new NotAChoiceHoles(word, string.Join(", ", choices.Select(choice => choice.Wire())));
        throw new JsonException(MessageText.Format(EvalFileText.NotAChoice, unknown));
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Wire());
}
