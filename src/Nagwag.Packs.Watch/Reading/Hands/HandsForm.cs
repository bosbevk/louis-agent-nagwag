using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.Story.Parsing;

namespace Nagwag.Packs.Watch.Reading.Hands;

/// <summary>The form a model says in what is in one person's hands.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class HandsForm
{
    /// <summary>The most tokens of an answer, which holds two short names.</summary>
    public const int AnswerTokens = 90;

    private const int ThingLetters = 45;
    private const int BagLetters = 30;

    /// <summary>What a model writes for a thing or a bag it can't make out.</summary>
    private static readonly string[] NotMadeOut = ["not clear", "not seen"];

    /// <summary>The longest an answer is waited for, since the look it belongs to waits with it.</summary>
    public static TimeSpan LongestAnswer { get; } = TimeSpan.FromSeconds(5);

    /// <summary>The form as a model is asked for it.</summary>
    public static ChatResponseFormat Format { get; } =
        ChatResponseFormat.ForJsonSchema<Answer>(FormWire.Options, nameof(HandsReading));

    /// <summary>What this answer says; a failure when it doesn't say whether the hands are seen.</summary>
    public static HandsReading Read(string answer)
    {
        var (form, _) = AnswerJson.Open(answer);
        using (form)
        {
            var fields = new FormFields();
            if (form?.RootElement is not { } root ||
                fields.FindChoice<HandsSeen>(root, NameOf(nameof(Answer.Hands))) is not { } hands)
                throw new ReadingFailedException(ReadingFailure.NotTheForm);

            return new HandsReading(hands, Find(nameof(Answer.Thing), ThingLetters),
                Find(nameof(Answer.Bag), BagLetters));

            string Find(string name, int letters)
            {
                var words = fields.FindWords(root, NameOf(name), letters) ?? "";
                return NotMadeOut.Contains(words, StringComparer.OrdinalIgnoreCase) ? "" : words;
            }
        }
    }

    private static string NameOf(string property) => JsonNamingPolicy.SnakeCaseLower.ConvertName(property);

    /// <summary>The form's parts, in the order they are answered.</summary>
    internal sealed record Answer(HandsSeen Hands, string Thing, string Bag);
}
