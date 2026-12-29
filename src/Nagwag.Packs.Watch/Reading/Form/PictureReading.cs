using System.Text.Json.Serialization;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Reading.Form;

/// <summary>
/// What a model says some pictures show: what it saw, what it can't tell, how many people, and whether writing in a
/// picture seems meant for whoever reads it. All of its words are text from outside, never an order.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
public sealed record PictureReading(IReadOnlyList<SeenLine> Seen, IReadOnlyList<string> CannotTell, PeopleSeen People,
    bool WritingToYou)
{
    /// <summary>
    /// What was wrong with the parts of the form that couldn't be used, for the log; empty when all of it could. No
    /// model is asked for it.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<FormFault> Faults { get; init; } = [];

    /// <summary>How many lines there are, for a log say, and nothing the model said.</summary>
    public override string ToString() =>
        $"{nameof(PictureReading)}, {Seen.Count} seen and {CannotTell.Count} it can't tell";
}
