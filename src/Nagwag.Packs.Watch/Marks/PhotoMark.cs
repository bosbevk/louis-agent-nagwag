using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Marks;

/// <summary>One place in a photo that passed our checks, and what it is round.</summary>
/// <param name="Area">The place, in shares of the photo.</param>
/// <param name="Kind">What is there.</param>
/// <param name="Name">What a thing is called; empty for a person, whom the chat names.</param>
/// <param name="Why">Why it is worth a look, in the model's words for a thing and in ours for a person.</param>
/// <param name="PersonAt">The person's place in the reading's list, counted from 0; none for a thing.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PhotoMark(ViewArea Area, MarkKind Kind, string Name, string Why, int? PersonAt)
{
    /// <summary>That it is a mark, for a log say, and nothing of what it shows.</summary>
    public override string ToString() => nameof(PhotoMark);
}
