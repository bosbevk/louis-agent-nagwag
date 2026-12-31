using Nagwag.Packs.Watch.Movements.Recording;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;

/// <summary>The Looking agent's whole answer about one photo.</summary>
/// <param name="Persons">The people, from left to right.</param>
/// <param name="Others">The animals and the things that matter.</param>
/// <param name="Changed">What stands open or changed; empty for nothing.</param>
/// <param name="CannotSee">What it couldn't see; empty for nothing.</param>
/// <param name="MayBeMore">Whether something may have been there that isn't in the answer.</param>
/// <param name="WordsLeftOut">
/// Whether its own words were left out, since writing in the photo may have given it those.
/// </param>
internal sealed record KeptStory(IReadOnlyList<KeptPerson> Persons, IReadOnlyList<KeptOther> Others, string Changed,
    string CannotSee, bool MayBeMore, bool WordsLeftOut)
{
    /// <summary>What is kept of the answer; none for a reading of another kind.</summary>
    public static KeptStory? Of(WatchPhotoRead read) => read.Story is { } story
        ? new KeptStory(
            [.. story.Persons.Select((person, at) => KeptPerson.Of(person, read.Names.ElementAtOrDefault(at)))],
            [.. story.Others.Select(KeptOther.Of)], story.Changed, story.CannotSee, story.MayBeMore,
            story.WritingToYou)
        : null;
}
