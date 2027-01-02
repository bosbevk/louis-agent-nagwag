using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe.Late;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Late;

/// <summary>
/// Questions that are judged while the finder is behind, and a row that looks at their photos afterwards. Its watch has
/// ended, so nothing takes away what waits to be told.
/// </summary>
internal sealed class LateRig : IAsyncDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan Takes = TimeSpan.FromSeconds(1.4);

    private LateRig()
    {
    }

    /// <summary>What it is made on.</summary>
    public JudgeRig Rig { get; } = new();

    /// <summary>What is tested.</summary>
    public PhotoJudge Judge => Rig.Follow.Story.Judge!;

    /// <summary>One with its watch at an end.</summary>
    public static async Task<LateRig> OpenAsync()
    {
        var made = new LateRig();
        made.Rig.Follow.Rig.Watch.HearTheEnd();
        await made.Rig.Follow.Rig.UntilAsync(() => made.Rig.Follow.Rig.Watch.Condition is WatchCondition.Off,
            "The end of the watch");
        return made;
    }

    /// <summary>This question goes out with none of its photos looked at, since the finder is too slow.</summary>
    public async Task<PhotoFinds> AskAsync(params EyePhoto[] photos)
    {
        Rig.Finder.TakesToLook = Takes;
        var (follow, clock) = (Rig.Follow.Rig, Rig.Follow.Rig.Clock);
        var asked = Judge.FindInPacketAsync([.. photos.Select(one => new SentPhoto(one.CaptureSequence, one))],
            Judge.Visit, CancellationToken.None);
        await follow.UntilAsync(() => clock.Runs(SpotLimits.PacketWaits) && clock.Runs(Takes), "The wait");
        clock.Advance(SpotLimits.PacketWaits);
        return await asked.WaitAsync(Patience);
    }

    /// <summary>The model sees this many people in it. The finder is then done with its newest photo.</summary>
    public async Task<PersonVerdict?> AnswerAsync(PhotoFinds finds, int people = 0)
    {
        var judged = Judge.Judge(finds, Counts(people), _ => { }, CancellationToken.None);
        await FinishAsync(finds.Photo);
        return judged.Verdict.Verdict;
    }

    /// <summary>The finder gets to the end of this look, and is quick from then on.</summary>
    public async Task FinishAsync(EyePhoto photo)
    {
        Rig.Follow.Rig.Clock.Advance(Takes);
        await Rig.Follow.Rig.UntilAsync(() => Rig.Book.FindDone(photo) is not null, "The late look");
        Rig.Finder.TakesToLook = TimeSpan.Zero;
    }

    /// <summary>An ordinary look in time, in which the model and the finder see as many people.</summary>
    public async Task LookAsync(EyePhoto photo, int people)
    {
        Show(people);
        var finds = await Judge.FindAsync(photo, CancellationToken.None);
        Judge.Judge(finds, Counts(people), _ => { }, CancellationToken.None);
    }

    /// <summary>A look in which the finder has people of these scores, from the left on.</summary>
    public async Task<Judgement> LookAsync(EyePhoto photo, double[] scores, int counted)
    {
        Show(scores);
        var finds = await Judge.FindAsync(photo, CancellationToken.None);
        return Judge.Judge(finds, Counts(counted), _ => { }, CancellationToken.None);
    }

    /// <summary>The row comes to this photo, and the finder sees so many people in it.</summary>
    public Task LookInTheRowAsync(EyePhoto photo, int people)
    {
        Show(people);
        return FinishTheRowAsync(photo);
    }

    /// <summary>The same with people of these scores, from the left on.</summary>
    public Task LookInTheRowAsync(EyePhoto photo, double[] scores)
    {
        Show(scores);
        return FinishTheRowAsync(photo);
    }

    private Task FinishTheRowAsync(EyePhoto photo)
    {
        Judge.Photos.Add(photo, isNews: true);
        return Judge.Photos.EndMovement().Done.WaitAsync(Patience);
    }

    /// <summary>The finder sees so many people in whatever it looks at from now on.</summary>
    public void Show(int people) => Show([.. Enumerable.Repeat(JudgeRig.Person.Score, people)]);

    private void Show(double[] scores) => Rig.Finder.Boxes =
    [
        .. scores.Select((score, at) => JudgeRig.Person with
        {
            Area = new ViewArea(0.1 + 0.3 * at, 0.3, 0.2, 0.6),
            Score = score
        })
    ];

    /// <summary>All that wait to be told of, which then wait no more.</summary>
    public IReadOnlyList<LatePerson> TakeAll()
    {
        List<LatePerson> all = [];
        while (Judge.Late.TakeNext() is { } next) all.Add(next);
        return all;
    }

    /// <summary>The photo of this second.</summary>
    public EyePhoto Photo(int number) => new(Rig.Follow.Camera.Still, "")
    {
        CaptureSequence = number,
        AskedAt = TimeSpan.FromSeconds(number).Ticks,
        CameAt = Rig.Follow.Rig.Clock.GetTimestamp(),
        TakenAt = new DateTimeOffset(2026, 12, 31, 14, 0, 0, TimeSpan.Zero).AddSeconds(number)
    };

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => Rig.DisposeAsync();

    private static ModelOpinion Counts(int people) =>
        ModelOpinion.Of(new DoingReading([], "", DoingSeen.Clear) { Count = people });
}
