using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;
using static Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes.PlantedProcesses;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;

/// <summary>
/// Who holds a part is read before a case, during it and after it, and means something else each time. A process that
/// couldn't be read gets one more moment, and only when nothing else stands in the way, and a reading that hangs is
/// given up at its deadline.
/// </summary>
/// <remarks>
/// The second look and the deadline wait on a clock that only the test moves, so a reading that has ended without that
/// was a single look. Every wait for a reading that should end is bounded in real time.
/// </remarks>
[Category("Integration")]
public sealed class HolderReadsTests
{
    private const int Unread = 202;
    private const int Stranger = 203;
    private const int Child = 501;

    /// <summary>What can't be read of the unread process, in the check's own words.</summary>
    private const string UnreadSays = "what pid 202 (python3) holds couldn't be read";

    /// <summary>How long after the first look the second one comes.</summary>
    private static readonly TimeSpan SecondLookAfter = TimeSpan.FromMilliseconds(200);

    /// <summary>How long one reading may take, a second look included.</summary>
    private static readonly TimeSpan ReadDeadline = TimeSpan.FromSeconds(8);

    /// <summary>The shortest time a timer can tell apart.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(1);

    /// <summary>How long, in real time, something that should happen may take on a slow machine.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// A short real wait, in which a reading that waited for nothing would have ended, and one that waited on the
    /// machine's own clock too.
    /// </summary>
    private static readonly TimeSpan Moment = SecondLookAfter + TimeSpan.FromMilliseconds(100);

    private PlantedProcesses _planted = null!;
    private WaitedClock _clock = null!;
    private HolderReads _reads = null!;

    /// <summary>What a reading that hangs waits for.</summary>
    private TaskCompletionSource _held = null!;

    /// <summary>When in a case a reading is taken.</summary>
    public enum CaseMoment
    {
        /// <summary>Before the case has built anything.</summary>
        Before,

        /// <summary>While the case has its rig.</summary>
        During,

        /// <summary>Once the rig has stopped.</summary>
        After
    }

    /// <summary>What can stand in a case's way beside a process that couldn't be read.</summary>
    public enum Obstacle
    {
        /// <summary>A process nobody of the runner's started has the node.</summary>
        Outsider,

        /// <summary>The processes can't be listed.</summary>
        NoList,

        /// <summary>A node can't be followed to where it leads.</summary>
        UnfollowedNode
    }

    /// <summary>A case that needs the pins, on a clock that stands still, with no process but the runner.</summary>
    [SetUp]
    public void SetTheCase()
    {
        _planted = new PlantedProcesses();
        _clock = new WaitedClock();
        _reads = ReadsOf(Pins);
        _held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>Lets go of a reading that still hangs, and the copy goes.</summary>
    [TearDown]
    public void RemoveTheCopy()
    {
        _held.TrySetResult();
        _planted.Dispose();
    }

    /// <summary>
    /// What a process of the runner's holds stops a case that hasn't started, is the rig's own while the case runs, and
    /// was left behind once it has stopped. Each reading is kept under its own moment.
    /// </summary>
    [Test]
    public async Task EachReading_HasItsOwnJudge()
    {
        _reads = ReadsOf(Video);
        _planted.WriteStill(Child, parent: Runner);

        foreach (var moment in Enum.GetValues<CaseMoment>()) await InTimeAsync(ReadAsync(moment));

        Assert.That(new[] { _reads.Before, _reads.During, _reads.After }.Select(reading => reading?.Verdict.Outcome),
            Is.EqualTo(new HolderVerdict.Answer?[]
            {
                HolderVerdict.Answer.HeldByAnother, HolderVerdict.Answer.Proceed, HolderVerdict.Answer.LeftBehind
            }));
    }

    /// <summary>A reading is kept under its own moment alone, with all that it found and when.</summary>
    [Test]
    public async Task AReading_IsKeptWithWhatItFound([Values] CaseMoment moment)
    {
        _planted.WriteProcess(33, "daemon", user: Root);
        RefuseReading(_planted.PathOf("proc/33/maps"));

        var reading = await InTimeAsync(ReadAsync(moment));

        Assert.Multiple(() =>
        {
            Assert.That(new[] { _reads.Before, _reads.During, _reads.After },
                Is.EqualTo(Enum.GetValues<CaseMoment>().Select(each => each == moment ? reading : null)));
            Assert.That((reading.Verdict, reading.Explanation, reading.IsSecondLook),
                Is.EqualTo((HolderVerdict.Proceed, "", false)));
            Assert.That(reading.Found.OtherUsersUnreadable, Is.EqualTo(1));
            Assert.That(reading.Utc, Is.EqualTo(_clock.GetUtcNow()));
        });
    }

    /// <summary>
    /// A process that is just ending can't be read for a moment. So everything is read once more, not sooner than that
    /// moment, and what stood in the way is gone.
    /// </summary>
    [Test]
    public async Task AProcessUnreadForAMoment_IsReadOnceMore([Values] CaseMoment moment)
    {
        _planted.WriteUnreadProcess(Unread, "python3");
        var reading = ReadAsync(moment);
        await _clock.UntilWaitedForAsync(SecondLookAfter);
        _clock.Advance(SecondLookAfter - Tick);
        await Task.Delay(Moment);
        Assert.That(reading.IsCompleted, Is.False, "ended before the second look was due");

        _planted.EndProcess(Unread);
        _clock.Advance(Tick);
        var read = await InTimeAsync(reading);

        Assert.That((read.Verdict, read.Explanation, read.IsSecondLook, read.Utc, read.Found.OwnUserUnreadable.Count),
            Is.EqualTo((HolderVerdict.Proceed, "", true, _clock.GetUtcNow(), 0)));
    }

    /// <summary>
    /// A process that still can't be read at the second look stops the case. There is no third look, and nobody says
    /// that the device was held.
    /// </summary>
    [Test]
    public async Task AProcessUnreadTwice_IsNotReadAThirdTime([Values] CaseMoment moment)
    {
        _planted.WriteUnreadProcess(Unread, "python3");
        var reading = ReadAsync(moment);
        await _clock.LetPassAsync(SecondLookAfter);
        var read = await InTimeAsync(reading);

        Assert.That((read.Verdict, read.Explanation, read.IsSecondLook),
            Is.EqualTo((new HolderVerdict(HolderVerdict.Answer.HeldByAnother, UnreadSays), CouldNotBeTold(UnreadSays),
                true)));
    }

    /// <summary>The second look reads everything, and counts also when it finds what the first one didn't.</summary>
    [Test]
    public async Task AHolderFoundByTheSecondLook_Counts([Values] CaseMoment moment)
    {
        _planted.WriteUnreadProcess(Unread, "python3");
        var reading = ReadAsync(moment);
        await _clock.UntilWaitedForAsync(SecondLookAfter);
        _planted.EndProcess(Unread);
        PlantAStranger();
        _clock.Advance(SecondLookAfter);
        var read = await InTimeAsync(reading);

        Assert.That((read.Verdict.Outcome, read.Explanation),
            Is.EqualTo((HolderVerdict.Answer.HeldByAnother, $"the device was held: {StrangerSays}")));
    }

    /// <summary>
    /// Where more than an unread process stands in the way, a second look could only lose sight of it. So the first one
    /// counts at once, and says that the device was held only when somebody was seen to hold it.
    /// </summary>
    [Test]
    public async Task WhatIsMoreThanUnread_IsSettledAtOnce([Values] CaseMoment moment, [Values] Obstacle obstacle)
    {
        _planted.WriteUnreadProcess(Unread, "python3");
        string explained = Plant(obstacle);

        var read = await InTimeAsync(ReadAsync(moment));

        Assert.That((read.Verdict.Outcome, read.Explanation, read.IsSecondLook),
            Is.EqualTo((HolderVerdict.Answer.HeldByAnother, explained, false)));
    }

    /// <summary>
    /// While a case runs, its rig's own still doesn't stand in the way of a second look at another process. Nor does it
    /// make anyone say that the device was held.
    /// </summary>
    [Test]
    public async Task DuringACase_TheRigsOwnHold_DoesNotPreventASecondLook()
    {
        _reads = ReadsOf(Video);
        _planted.WriteStill(Child, parent: Runner);
        _planted.WriteUnreadProcess(Unread, "python3");

        var reading = _reads.ReadDuringAsync();
        await _clock.LetPassAsync(SecondLookAfter);
        var read = await InTimeAsync(reading);

        Assert.That((read.IsSecondLook, read.Explanation), Is.EqualTo((true, CouldNotBeTold(UnreadSays))));
    }

    /// <summary>What the runner itself left behind was seen, and no second look may lose it.</summary>
    [Test]
    public async Task AfterACase_WhatWasLeftBehind_IsSettledAtOnce()
    {
        _planted.WriteProcess(Runner, "runner", mapped: [_planted.PathOf(Pins)]);
        _planted.WriteUnreadProcess(Unread, "python3");

        var read = await InTimeAsync(_reads.ReadAfterAsync());

        string left = $"pid 500 (runner) holds {_planted.PathOf(Pins)}";
        Assert.That((read.Verdict, read.Explanation), Is.EqualTo(
            (new HolderVerdict(HolderVerdict.Answer.LeftBehind, left), $"the device was held: {left}")));
    }

    /// <summary>A login's own processes refuse at every look and stop nothing, so nobody waits for them.</summary>
    [Test]
    public async Task ALoginsOwnProcesses_AreNotWaitedFor([Values] CaseMoment moment)
    {
        _planted.WriteUnreadProcess(Unread, "sshd-session");

        var read = await InTimeAsync(ReadAsync(moment));

        Assert.That((read.Verdict, read.IsSecondLook, read.Found.OwnUserUnreadable.Count),
            Is.EqualTo((HolderVerdict.Proceed, false, 1)));
    }

    /// <summary>
    /// A reading that hangs is given up at its deadline, by the name of its moment. Whatever it finds once it goes on
    /// is kept nowhere and written nowhere.
    /// </summary>
    [TestCase(CaseMoment.Before, "the reading before the case")]
    [TestCase(CaseMoment.During, "the reading during the case")]
    [TestCase(CaseMoment.After, "the reading after the case")]
    public async Task AReadingPastItsDeadline_IsGivenUp_AndNeverKept(CaseMoment moment, string call)
    {
        _planted.WriteUnreadProcess(Unread, "python3");
        var reading = StartAReadingThatHangs(moment);
        await _clock.LetPassAsync(ReadDeadline);
        await Task.WhenAny(reading, Task.Delay(Patience));
        Assert.That(reading.Exception?.InnerException, Is.TypeOf<TimeoutException>()
            .With.Message.EqualTo($"{call} hadn't ended at its deadline of 00:00:08"));

        // It goes on now, and its second look, the last thing it waits for, shows that it does.
        _held.SetResult();
        await _clock.LetPassAsync(SecondLookAfter);
        await Task.Delay(Moment);

        Assert.That(new[] { _reads.Before, _reads.During, _reads.After }, Is.All.Null, "kept");
        Assert.That((_reads.WriteLines().Count(), _reads.WriteRows("case-1", 0).Count()), Is.EqualTo((0, 0)));
    }

    /// <summary>A reading that ends a tick before its deadline counts like any other.</summary>
    [Test]
    public async Task AReadingJustInTime_Counts([Values] CaseMoment moment)
    {
        var reading = StartAReadingThatHangs(moment);
        await _clock.UntilWaitedForAsync(ReadDeadline);
        _clock.Advance(ReadDeadline - Tick);
        await Task.Delay(Moment);
        Assert.That(reading.IsCompleted, Is.False, "given up before its deadline");

        _held.SetResult();
        var read = await InTimeAsync(reading);

        Assert.That(read.Verdict, Is.EqualTo(HolderVerdict.Proceed));
        Assert.That(new[] { _reads.Before, _reads.During, _reads.After }, Has.Exactly(1).SameAs(read));
    }

    /// <summary>The nodes are named once, as somebody first looks, so every reading of a case is of the same.</summary>
    [Test]
    public async Task TheNodes_AreNamedOnce_AtTheFirstLook()
    {
        int named = 0;
        _reads = new HolderReads(_planted.PathOf("proc"), Runner, () =>
        {
            named++;
            return [_planted.PathOf(Pins)];
        }, _clock);
        Assert.That(named, Is.Zero, "before anyone looked");

        foreach (var moment in Enum.GetValues<CaseMoment>()) await InTimeAsync(ReadAsync(moment));

        Assert.That(named, Is.EqualTo(1));
    }

    /// <summary>
    /// Each reading that was taken gives its counts as rows, under its own moment and time. What the runner holds
    /// itself or through a process it started stands apart from what others hold.
    /// </summary>
    [Test]
    public async Task EachReading_IsWrittenAsRows()
    {
        _reads = ReadsOf(Pins, Video);
        _planted.WriteStill(Child, parent: Runner);
        _planted.WriteProcess(Runner, "runner", mapped: [_planted.PathOf(Pins)]);
        PlantAStranger();
        _planted.WriteUnreadProcess(Unread, "python3");
        var readAt = _clock.GetUtcNow();
        await InTimeAsync(ReadAsync(CaseMoment.Before));
        _clock.Advance(SecondLookAfter);
        await InTimeAsync(ReadAsync(CaseMoment.After));

        var rows = _reads.WriteRows("case-1", 4).ToArray();

        Assert.That(rows.Take(5).Select(row => row.WriteAsLine()), Is.EqualTo(new[]
        {
            RowOf("held by the runner before,holds,,2"), RowOf("held by others before,holds,,1"),
            RowOf("unread of our own user before,processes,,1"), RowOf("unread of other users before,processes,,0"),
            RowOf("links not followed before,nodes,,0")
        }));
        Assert.That(rows.Skip(5).Select(row => (row.Utc, IsAfter: row.Instrument.EndsWith(" after"))),
            Is.EqualTo(Enumerable.Repeat((readAt + SecondLookAfter, IsAfter: true), 5)));

        string RowOf(string cells) => $"case-1,4,{readAt.UtcDateTime:O},{cells},,\n";
    }

    /// <summary>When the processes couldn't be listed nothing was counted, so no row says 0.</summary>
    [Test]
    public async Task WithNoList_NoCountIsWritten()
    {
        Plant(Obstacle.NoList);

        await InTimeAsync(ReadAsync(CaseMoment.Before));

        Assert.That(_reads.WriteRows("case-1", 0).Select(row => row.Observed),
            Is.EqualTo(new decimal?[] { null, null, null, null, null }));
    }

    /// <summary>
    /// What a row can't hold is told in words: when it was, what it means, and every process that was found, one that
    /// stops nothing too.
    /// </summary>
    [Test]
    public async Task EachReading_IsToldInWords()
    {
        _planted.WriteUnreadProcess(Unread, "sshd-session");
        await InTimeAsync(ReadAsync(CaseMoment.Before));
        PlantAStranger();
        await InTimeAsync(ReadAsync(CaseMoment.During));

        string[] lines = [.. _reads.WriteLines()];

        string readAt = $"{_clock.GetUtcNow().UtcDateTime:O}";
        Assert.That(lines, Has.Length.EqualTo(5));
        Assert.That(lines[0], Is.EqualTo($"holders before, {readAt}: nobody in the way"));
        Assert.That(lines[1], Does.Contain("202").And.Contain("sshd-session"));
        Assert.That(lines[2], Is.EqualTo($"holders during, {readAt}: the device was held: {StrangerSays}"));
        Assert.That(string.Concat(lines[3..]), Does.Contain("stranger").And.Contain("sshd-session"));
    }

    /// <summary>What a stranger's hold of the pins is called.</summary>
    private string StrangerSays => $"pid 203 (stranger) holds {_planted.PathOf(Pins)}";

    /// <summary>What is said when nobody was seen to hold the device, and somebody might.</summary>
    private static string CouldNotBeTold(string because) =>
        $"it couldn't be told whether the device was held: {because}";

    /// <summary>The readings of a case whose rig opens these nodes.</summary>
    private HolderReads ReadsOf(params string[] nodes) =>
        new(_planted.PathOf("proc"), Runner, () => [.. nodes.Select(_planted.PathOf)], _clock);

    /// <summary>Takes the reading of this moment.</summary>
    private Task<HolderReads.Reading> ReadAsync(CaseMoment moment) => moment switch
    {
        CaseMoment.Before => _reads.ReadBeforeAsync(),
        CaseMoment.During => _reads.ReadDuringAsync(),
        CaseMoment.After => _reads.ReadAfterAsync(),
        _ => throw new ArgumentOutOfRangeException(nameof(moment))
    };

    /// <summary>
    /// Starts a reading that hangs as it names the nodes. It has a thread of its own, so one that kept its caller
    /// waiting would fail the test and not hang it.
    /// </summary>
    private Task<HolderReads.Reading> StartAReadingThatHangs(CaseMoment moment)
    {
        _reads = new HolderReads(_planted.PathOf("proc"), Runner, () =>
        {
            _held.Task.Wait();
            return [_planted.PathOf(Pins)];
        }, _clock);

        return Task.Run(() => ReadAsync(moment));
    }

    /// <summary>Puts this in the way of the case, beside what is there, and gives the words to tell it in.</summary>
    private string Plant(Obstacle obstacle)
    {
        switch (obstacle)
        {
            case Obstacle.Outsider:
                PlantAStranger();
                return $"the device was held: {StrangerSays}; {UnreadSays}";

            case Obstacle.NoList:
                Directory.Delete(_planted.PathOf("proc"), recursive: true);
                return CouldNotBeTold("the processes couldn't be listed");

            case Obstacle.UnfollowedNode:
                // A name longer than the system takes can't be followed, on any system.
                string node = $"dev/{new string('a', 300)}";
                _reads = ReadsOf(node, Pins);
                return CouldNotBeTold($"where {_planted.PathOf(node)} leads couldn't be read; {UnreadSays}");

            default:
                throw new ArgumentOutOfRangeException(nameof(obstacle));
        }
    }

    /// <summary>Plants a process the runner didn't start, which has the pins.</summary>
    private void PlantAStranger() =>
        _planted.WriteProcess(Stranger, "stranger", mapped: [_planted.PathOf(Pins)]);

    /// <summary>Waits for a reading that should end. A hang fails by its name.</summary>
    private static async Task<HolderReads.Reading> InTimeAsync(Task<HolderReads.Reading> reading)
    {
        await Task.WhenAny(reading, Task.Delay(Patience)).ConfigureAwait(false);
        Assert.That(reading.IsCompleted, "in time, the reading ends");

        return await reading.ConfigureAwait(false);
    }
}
