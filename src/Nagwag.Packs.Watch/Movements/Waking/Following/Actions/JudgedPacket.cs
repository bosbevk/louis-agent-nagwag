using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Actions;

/// <summary>What the person finder found for one question about a few photos, and the verdict on its answer.</summary>
internal sealed class JudgedPacket
{
    private readonly PhotoJudge? _judge;
    private readonly PhotoFinds? _finds;
    private readonly Action<WatchVerdict> _raised;
    private readonly CancellationToken _stop;

    private JudgedPacket(PhotoJudge? judge, PhotoFinds? finds, Action<WatchVerdict> raised, CancellationToken stop) =>
        (_judge, _finds, _raised, _stop) = (judge, finds, raised, stop);

    /// <summary>The close-ups that go along; none where no person finder looks.</summary>
    public IReadOnlyList<CloseUp> CloseUps => _finds?.CloseUps ?? [];

    /// <summary>Why no close-up goes along, for the log. It says nothing where one does.</summary>
    public AwakeLogMessage WhyNoCloseUp => _finds switch
    {
        null => AwakeLogMessage.NoFinder,
        { Finder.Said: SpotterSaid.None } => AwakeLogMessage.FinderSawNobody,
        { Finder.Said: SpotterSaid.Person or SpotterSaid.PersonOrAnimal } => AwakeLogMessage.NoneCut,
        { HasFailed: true } => AwakeLogMessage.FinderFailed,
        _ => AwakeLogMessage.NoCloseUp
    };

    /// <summary>Has the person finder say what is on the photos of this question.</summary>
    /// <param name="story">What looks, with the finder it goes by.</param>
    /// <param name="question">The question, whose photos have the numbers the model knows them by.</param>
    /// <param name="earlier">The photos it was made from.</param>
    /// <param name="current">The newest photo, which a collage leaves without a number.</param>
    /// <param name="stop">What calls it off.</param>
    /// <param name="visit">Who is there in the visit the photos are of; left out, that is the one that goes on.</param>
    public static async Task<JudgedPacket> FindAsync(StoryLook story, DoingQuestion question,
        IReadOnlyList<VisitPhoto> earlier, EyePhoto current, CancellationToken stop, VisitVerdicts? visit = null)
    {
        var photos = earlier.ToDictionary(photo => (long)photo.Number, photo => photo.Photo);
        var sent = question.Photos.Where(photo => photos.ContainsKey(photo.Number))
            .Select(photo => new SentPhoto(photo.Number, photos[photo.Number])).ToList();
        sent.Add(new SentPhoto(question.Newest is null ? question.Photos[^1].Number : null, current));

        var finds = story.Judge is { } judge
            ? await judge.FindInPacketAsync(sent, visit ?? judge.Visit, stop)
            : null;
        return new JudgedPacket(story.Judge, finds, RecordRaised, stop);

        void RecordRaised(WatchVerdict verdict) => story.RecordTestRead?.Invoke(
            new WatchPhotoRead(current, WatchPhotoStage.Action, null, null)
            {
                Verdict = verdict,
                Found = story.Judge?.ListFound(current)
            });
    }

    /// <summary>Where the one person in its newest photo is; none with no box of them, or with more than one.</summary>
    public ViewArea? Place => FoundPerson.ListIn(_finds?.Newest) is [{ MayBeAnimal: false } one] ? one.Area : null;

    /// <summary>The verdict on this answer, or on none; nothing where no person finder looks.</summary>
    public WatchVerdict? Judge(DoingReading? answer) => _finds is { } finds
        ? _judge!.Judge(finds, answer is null ? ModelOpinion.NoAnswer : ModelOpinion.Of(answer), _raised, _stop).Verdict
        : null;
}
