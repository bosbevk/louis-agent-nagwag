using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking;

/// <summary>
/// The woken AI may find nothing worth telling, and code holds that against what the photo's reader saw. Whoever was
/// noticed and never told of still reaches the person: in the program's own sentence, or by the sensors' line.
/// </summary>
public sealed class NothingNewTests
{
    /// <summary>
    /// A photo that shows nobody, one the reader can't tell of, and one with writing meant for the reader say nothing
    /// of who was noticed, so the sensors' line does.
    /// </summary>
    [TestCase(PeopleSeen.None, false)]
    [TestCase(PeopleSeen.CannotTell, false)]
    [TestCase(PeopleSeen.None, true)]
    public async Task AFirstPhotoThatShowsNobodyForSure_LeavesTheSensorsLine(PeopleSeen people, bool writing)
    {
        await using var rig = new AwakeRig();
        rig.FindNothingNew(people, writing);
        var at = rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That((rig.Told.Count, string.Join(",", rig.Shown.Select(news => news.When))),
            Is.EqualTo((0, $"{at}")));
        Assert.That(rig.Log.Lines.Single().Text, Does.EndWith("nothing new, so the sensors' line was shown."));
    }

    /// <summary>The same once somebody was told of: the reader can't say that it is still only them.</summary>
    [TestCase(PeopleSeen.None, false)]
    [TestCase(PeopleSeen.CannotTell, false)]
    [TestCase(PeopleSeen.One, true)]
    public async Task ALaterPhotoThatDoesntShowTheSame_LeavesTheSensorsLine(PeopleSeen people, bool writing)
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.FindNothingNew(people, writing);
        var later = rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);

        Assert.That((rig.Told.Count, string.Join(",", rig.Shown.Select(news => news.When))),
            Is.EqualTo((1, $"{later}")));
    }

    /// <summary>People nobody told of are told of in the program's own sentence, with the photo to open.</summary>
    [TestCase(PeopleSeen.One)]
    [TestCase(PeopleSeen.MoreThanOne)]
    public async Task PeopleInTheFirstPhoto_AreToldOfByTheProgram(PeopleSeen people)
    {
        await using var rig = new AwakeRig();
        rig.FindNothingNew(people);
        var at = rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That((rig.Told.SingleOrDefault(), rig.Shown.Count, rig.Offered.Count), Is.EqualTo(
            (new AwakeNews(at, Said: null, Why: null, HasPhoto: true, Sees: people) { Asks = true }, 0, 1)));
    }

    /// <summary>With no photo to open there is nothing to offer, so the sensors' line is shown.</summary>
    [Test]
    public async Task PeopleInAPhotoThatCantBeOffered_LeaveTheSensorsLine()
    {
        await using var rig = new AwakeRig();
        rig.Screen.Reason = "No photo opens here.";
        rig.FindNothingNew(PeopleSeen.One);
        rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That((rig.Told.Count, rig.Shown.Count), Is.EqualTo((0, 1)));
    }

    /// <summary>More people than the person was told of are news, whatever the AI makes of them.</summary>
    [Test]
    public async Task MorePeopleThanBefore_AreToldOf()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.FindNothingNew(PeopleSeen.MoreThanOne);
        rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Told.Select(news => news.Sees), Is.EqualTo(new PeopleSeen?[] { null, PeopleSeen.MoreThanOne }));
    }

    /// <summary>
    /// Both sensors' lines of one movement and those of two more are one line, with the first one's own time, the last
    /// one's and how many there were. A sensor that joins one of them afterwards brings no second line.
    /// </summary>
    [Test]
    public async Task SeveralHeldMovements_AreOneLine()
    {
        await using var rig = new AwakeRig();
        DateTimeOffset first = default, last = default;
        rig.Model = async (_, _) =>
        {
            first = rig.MoveAfterSeconds(3, NoticingSensors.Radar);
            rig.MoveAfterSeconds(3, NoticingSensors.MotionSensor);
            last = rig.MoveAfterSeconds(3, NoticingSensors.Radar);
            rig.FindNothingNew(PeopleSeen.None);
            await rig.SayAsync("A man sits at the desk.");
        };
        rig.Move();
        await rig.UntilWokenAsync(2);
        rig.Lines.Tell(new News(EyeNews.MotionNoticed, last));

        Assert.That(rig.Shown.Select(news => (news.When, news.LastAt, news.Kind, news.Times)),
            Is.EqualTo(new[] { (first, (DateTimeOffset?)last, EyeNews.BothNoticed, 3) }));
    }

    /// <summary>More movements than one turn is told of are counted in the line too, and none shows up later.</summary>
    [TestCase(PeopleSeen.None, 25)]
    [TestCase(PeopleSeen.One, 0)]
    public async Task MoreMovementsThanATurnIsToldOf_LeaveNoLineBehind(PeopleSeen people, int counted)
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.FindNothingNew(people);
        // The next look follows at once, so it is held until all have moved, or they fall into several looks. It is
        // held inside the ask: an answer that isn't there yet would count the person as busy, and show the lines.
        var room = new TaskCompletionSource<bool>();
        rig.Person = _ =>
        {
            room.Task.Wait(TimeSpan.FromSeconds(20));
            return room.Task;
        };
        // All within the ten seconds a line is held.
        for (var movement = 0; movement < 25; movement++)
        {
            rig.Clock.Advance(TimeSpan.FromMilliseconds(300));
            rig.Move();
        }

        rig.Clock.Advance(TimeSpan.FromSeconds(1));
        room.SetResult(true);
        await rig.UntilWokenAsync(2);
        rig.Lines.GiveUp();

        Assert.That((rig.Shown.Count, rig.Shown.Sum(news => news.Times)),
            Is.EqualTo((counted == 0 ? 0 : 1, counted)));
    }

    /// <summary>An answer of hidden letters alone tells nobody anything, so it counts as a turn that failed.</summary>
    [TestCase("\u200b\u200b")]
    [TestCase("\u2060 .")]
    public async Task AnAnswerNobodyCanRead_IsAFailedTurn(string answer)
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => rig.SayAsync(answer);
        rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That((rig.Told.Single().Said, rig.Told.Single().Why, rig.Shown.Count),
            Is.EqualTo(((string?)null, (NoLook?)NoLook.AiFailed, 1)));
    }

    /// <summary>A turn that was broken off and still runs takes no photo and ends nothing in the next one.</summary>
    [Test]
    public async Task ATurnLeftBehind_WritesNothingInTheNext()
    {
        await using var rig = new AwakeRig();
        var late = new TaskCompletionSource();
        var wrote = new TaskCompletionSource<(bool TookPhoto, bool Ended)>();
        rig.Model = async (_, stop) =>
        {
            await late.Task;
            rig.Turn.NoteTrouble(NoLook.Refused, "Words of the first turn.", stop);
            var photo = rig.Turn.TakePhoto(stop);
            wrote.SetResult((photo is not null,
                rig.Turn.TryConclude(Finding.CannotTell, "Words of the first turn.", stop)));
        };
        rig.Move();
        await rig.UntilAsync(() => rig.Calls.Count == 1 && rig.Clock.CountSet(rig.Limits.TurnTime) > 0, "The turn");
        rig.Clock.Advance(rig.Limits.TurnTime);
        await rig.UntilToldAsync(1);
        var second = new TaskCompletionSource();
        rig.Model = (_, _) => second.Task;
        rig.MoveAfter(minutes: 2);
        await rig.UntilAsync(() => rig.Calls.Count == 2, "The second turn");
        late.SetResult();
        var written = await wrote.Task.WaitAsync(TimeSpan.FromSeconds(20));
        second.SetResult();
        await rig.UntilWokenAsync(2);

        Assert.That((written, rig.Told.Count(news => news.Said is not null)), Is.EqualTo(((false, false), 0)));
    }
}
