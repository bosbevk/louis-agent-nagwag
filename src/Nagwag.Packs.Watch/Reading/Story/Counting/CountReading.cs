using Nagwag.Packs.Watch.Reading.CloseUps;

namespace Nagwag.Packs.Watch.Reading.Story.Counting;

/// <summary>What a model answers when it is asked for one photo alone who is there, and for nothing else.</summary>
/// <param name="Seen">Whether the photo shows enough; none when it didn't say.</param>
/// <param name="What">Who or what is there, in its own words, which are text from outside; empty for nothing.</param>
/// <param name="People">How many people it counts.</param>
/// <param name="CloseUps">What it sees on each close-up, in order; none when it got none.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record CountReading(PhotoClearness? Seen, string What, int People, IReadOnlyList<CloseUpSeen> CloseUps)
{
    /// <summary>
    /// How many people that makes; none when it sees nobody in a photo that hardly shows anything, which is never that
    /// nobody is there.
    /// </summary>
    public int? Count => People > 0 || Seen is PhotoClearness.Clear ? People : null;

    /// <summary>How many it counts, for a log say, and nothing the model said.</summary>
    public override string ToString() => $"{nameof(CountReading)}, {People} people";
}
