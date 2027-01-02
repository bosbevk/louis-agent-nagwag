using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking.Following;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Stills.Fixed;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Movements.Waking;

/// <summary>What the waking works with. It owns none of it.</summary>
/// <param name="Host">The program's model, person and screen.</param>
/// <param name="Turn">The turn the AI's tools write in.</param>
/// <param name="Hold">Looks at the Eye right before each ask for a photo nobody asked for.</param>
/// <param name="Offered">Where a photo the person was told of is kept.</param>
/// <param name="CanLook">Whether the AI has a tool to look with, which takes the person's consent.</param>
/// <param name="Log">Where each turn is written down.</param>
/// <param name="Lines">The sensors' own news, which it holds back while it looks after what moved.</param>
/// <param name="People">The names that were given in this chat, the only ones the AI's words may hold.</param>
/// <param name="First">What gives the first word about a new visit; none where nothing can look.</param>
/// <param name="RefusalOf">What tells why the model's provider turned a turn down; left out, nothing does.</param>
/// <param name="Story">What looks without the AI and remembers the visit; none, and the AI looks by itself.</param>
internal sealed record AwakeParts(IAwakeHost Host, AwakeTurn Turn, PhotoLock Hold, OfferedPhotos Offered,
    bool CanLook, AwakeLog Log, IHeldLines Lines, PeopleInThisChat People, FirstLook? First = null,
    Func<Exception, ModelRefusal>? RefusalOf = null, StoryLook? Story = null)
{
    /// <summary>The local packet input, when the desktop host can supply one for the pretend camera.</summary>
    public DesktopPacketInput? PacketInput { get; init; }

    /// <summary>What weighs the person finder against the model; none where the program has no finder.</summary>
    public PhotoJudge? Judge { get; init; }

    /// <summary>Where the Eye's photos of every half second come from; none where nothing may look.</summary>
    public StreamSource? Stream { get; init; }

    /// <summary>Whose packet of the stream is read next; left out, the watch has a line of its own.</summary>
    public ReadingTurns? PacketTurns { get; init; }

    /// <summary>What the watch's photos go through on their way to the reader.</summary>
    public PassedPhotos Passed { get; init; } = new();

    /// <summary>Fits the watch's readers, where their readings go, and what their photos go through.</summary>
    public AwakeParts WithReaders(PictureReader? reader, EyePhotographer photographer, WakeLimits limits,
        Action<WatchPhotoRead>? record, PassedPhotos passed)
    {
        if (reader is null) return this;

        // A person may ask for a photo that the model still reads, and the finder has looked at it by then.
        if (Judge is { } judge && !reader.GivesPlaces)
            passed.FindMarks = photo => JudgedMarks.OfThings(judge.FindDone(photo));

        passed.Finder = Judge?.Photos;
        return this with
        {
            Passed = passed,
            Stream = photographer.Stream,
            // With a finder, the visit's first look asks who is there by itself, so a word before it would only be a
            // second opinion on the same photo.
            First = Judge is not null
                ? null
                : new FirstLook(photographer, reader, limits.Photo, limits.Thinking)
                {
                    RecordTestRead = record,
                    Passed = passed
                },
            Story = new StoryLook(Turn, photographer, reader, limits, People, TimeProvider.System, Offered.Has)
            {
                RecordTestRead = record,
                Judge = Judge,
                Found = finding => Host.TellFinding(finding),
                Passed = passed
            }
        };
    }

    /// <summary>
    /// Fits what finds people before a model looks, where the program has it, and with it what a burst of stills goes
    /// by unless this input is given.
    /// </summary>
    public AwakeParts WithSpotter(FittedSpotter? fitted, DesktopPacketInput? input, WakeLimits limits)
    {
        if (fitted is null) return this with { PacketInput = input };

        var tracker = new LocalTracker(fitted.Limits.Tracks, TimeProvider.System);
        var book = new StillBook(fitted.Spotter, tracker)
        { FixedAnimals = new FixedAnimals(fitted.Limits.FixedAnimals) };
        var judge = new PhotoJudge(book, fitted.Limits, Log, TimeProvider.System);
        var checkpoints = (int)(limits.TurnTime / SpotLimits.FreshFor);
        return this with
        {
            Judge = judge,
            PacketInput = input ?? new DesktopPacketInput(checkpoints, SpotLimits.FreshFor, judge.ObserveAsync)
        };
    }

    /// <summary>Why the model's provider turned a turn down, which a reading that failed says itself.</summary>
    public ModelRefusal FindRefusal(Exception fault)
    {
        if (fault is ReadingFailedException { Why: ReadingFailure.NoCredit }) return ModelRefusal.CreditUsedUp;

        var refusal = RefusalOf?.Invoke(fault) ?? ModelRefusal.Other;
        return refusal is ModelRefusal.BudgetReached ? ModelRefusal.NotRefused : refusal;
    }

    /// <summary>
    /// A turn begins for this, and with a visit's first one nobody is known to be here any more.
    /// </summary>
    public void BeginTurn(bool isNewVisit, PhotoEvent now)
    {
        Lines.BeginTurn();
        Passed.BeginTurn(isNewVisit, now);
        if (!isNewVisit) return;

        People.BeginVisit();
        Log.FirstLine.BeginVisit(now.At);
    }
}
