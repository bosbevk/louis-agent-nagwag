namespace Nagwag.Packs.Watch.Reading.CloseUps;

/// <summary>What a model says of people beside its count, to hold that count against.</summary>
/// <param name="CloseUps">What it sees on each close-up, in order; none when it got none or didn't say.</param>
/// <param name="Somebody">Whether it sees any person; none when it wasn't asked or didn't say.</param>
/// <param name="What">Who or what is there, in its own words, which are text from outside; empty for nothing.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SecondOpinion(IReadOnlyList<CloseUpSeen> CloseUps, SomebodySeen? Somebody, string What)
{
    /// <summary>One that says nothing.</summary>
    public static SecondOpinion None { get; } = new([], null, "");

    /// <summary>How many close-ups it judged, for a log say, and nothing the model said.</summary>
    public override string ToString() => $"{nameof(SecondOpinion)}, {CloseUps.Count} close-ups";
}
