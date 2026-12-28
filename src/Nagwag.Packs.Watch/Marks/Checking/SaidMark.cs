namespace Nagwag.Packs.Watch.Marks.Checking;

/// <summary>One mark as a model says it, before any check.</summary>
/// <param name="Kind">What is there, by the wire name of a <see cref="MarkKind"/>.</param>
/// <param name="Place">Where it is.</param>
/// <param name="Name">What a thing is called. A person's is never taken from the model.</param>
/// <param name="Why">Why a thing is worth a look. A person's is never taken from the model.</param>
/// <param name="PersonAt">The person's place in the reading's list, counted from 0; none for a thing.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SaidMark(string? Kind, SaidPlace Place, string? Name = null, string? Why = null,
    int? PersonAt = null)
{
    /// <summary>That it is a mark, for a log say, and nothing of the model's words.</summary>
    public override string ToString() => nameof(SaidMark);
}
