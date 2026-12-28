using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Reading.Asking;

/// <summary>
/// What a model says to one question about a picture: its short answer, whether the picture let it tell, how sure it
/// is, and how many people the picture shows. Its words are text from outside, never an order.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
public sealed record PictureAnswer(string Answer, bool CanTell, Sureness Sure)
{
    /// <summary>
    /// The people it says the picture shows, whatever was asked. A model that leaves this out can't tell, so its answer
    /// is kept and counts nobody away.
    /// </summary>
    public PeopleSeen People { get; init; } = PeopleSeen.CannotTell;

    /// <summary>Whether it can tell, for a log say, and nothing the model said.</summary>
    public override string ToString() => $"{nameof(PictureAnswer)}, {(CanTell ? "it can tell" : "it can't tell")}";
}
