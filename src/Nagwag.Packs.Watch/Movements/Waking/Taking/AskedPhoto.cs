using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking;

/// <summary>A photo of the visit with a model's answer about it, not yet held against what is known.</summary>
/// <param name="Photo">The photo.</param>
/// <param name="At">When it was taken, in UTC.</param>
/// <param name="People">The people the model was given to tell them by, which its answer counts on.</param>
/// <param name="Others">The same for animals and things.</param>
/// <param name="Reading">The answer.</param>
/// <param name="Skipped">How many photos came since the one read before it, and were read by nobody.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record AskedPhoto(EyePhoto Photo, DateTimeOffset At, IReadOnlyList<ListedPerson> People,
    IReadOnlyList<ListedOther> Others, StoryReading Reading, int Skipped)
{
    /// <summary>What the program made of who is in it; none where no person finder looks.</summary>
    public WatchVerdict? Verdict { get; init; }

    /// <summary>How many people that is for sure and for maybe; none likewise, or when nobody could tell.</summary>
    public CountedPeople? Counted { get; init; }

    /// <summary>
    /// The newer photo with somebody in it for which the rest of this empty one wasn't read; none as a rule.
    /// </summary>
    public EyePhoto? Sooner { get; init; }

    /// <summary>
    /// The answer with what a close-up shows in somebody's hands, which is asked while the person reads that they are
    /// there; none when nothing is open.
    /// </summary>
    public Task<StoryReading>? Hands { get; init; }

    /// <summary>Whether a packet's answer stands behind it, which was written down as such already.</summary>
    public bool IsOfAPacket { get; init; }
}
