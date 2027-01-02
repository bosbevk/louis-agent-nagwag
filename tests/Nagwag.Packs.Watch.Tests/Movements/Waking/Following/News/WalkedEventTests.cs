using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.News;

/// <summary>
/// An event as the window had it, second by second: the finder's own boxes, and looks and an AI as slow as they were.
/// One walks in, stands and walks out while a look is read, and then another walks in and vanishes where they stand.
/// </summary>
public sealed class WalkedEventTests
{
    /// <summary>Where the left side of the first one's box was from a second on; none is out of view.</summary>
    private static readonly (double From, double? Left)[] First =
    [
        (0, 0.13), (4, 0.30), (5, 0.35), (6, 0.43), (7, 0.48), (8, 0.52), (27, 0.43), (28, 0.35), (29, 0.26),
        (30, 0.17), (31, 0.08), (32, null)
    ];

    /// <summary>The same of the second one, whom nobody is near.</summary>
    private static readonly (double From, double? Left)[] Second =
    [
        (0, null), (43, 0.86), (44, 0.82), (45, 0.77), (46, 0.72), (47, 0.67), (48, 0.63), (49, 0.59), (50, 0.55),
        (51, 0.51), (52, 0.47), (61, null)
    ];

    private readonly List<(double At, string Line)> _told = [];
    private double _second;
    private bool _isQuiet;

    /// <summary>The event begins anew, and nobody was told anything.</summary>
    [SetUp]
    public void Begin()
    {
        _told.Clear();
        (_second, _isQuiet) = (0, false);
    }

    /// <summary>
    /// Each walk reaches the chat once, and who walked out isn't said to have gone unseen. However slowly the first
    /// photos were read, nothing of who may have been there comes behind the line that they are gone.
    /// </summary>
    /// <param name="firstReadAt">When the model first answers about the photos of every half second.</param>
    [TestCase(4)]
    [TestCase(15)]
    public async Task EachWalk_IsToldOnce(double firstReadAt)
    {
        var (halfSecond, second, lastPause, bursts) = (TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(1), 0, 0);
        PretendSpotter finder = null!;
        StillBook book = null!;
        await using var rig = new StreamRig(judge: awake =>
        {
            finder = new PretendSpotter(awake.Clock) { Boxes = Find() };
            book = new StillBook(finder, new LocalTracker(new TrackLimits(), awake.Clock));
            return new PhotoJudge(book, SpotLimits.Default, new AwakeLog(awake.Log), awake.Clock);
        });
        var (isFirstRead, shown) = (new TaskCompletionSource(), FollowRig.AMan());
        rig.Follow.Show(shown);
        await rig.MoveAsync();

        rig.Follow.ShowAfter(isFirstRead.Task, shown);
        await PassAsync(until: firstReadAt);
        isFirstRead.SetResult();
        // The next such line comes a minute after this one, so the clock waits until the first set is weighed.
        await UntilToldAsync("Maybe a person");
        await PassAsync(until: 26);
        await LookAsync(FollowRig.AMan(like: 1, spot: "middle"), readAt: 35, aiEndsAt: 38, quietAt: 33.5,
            tells: "they are back");
        var walkedOut = Lines();
        await PassAsync(until: 48);
        await LookAsync(FollowRig.InAJacket("red", "waits", "standing", "middle", like: null), 61, 68, quietAt: 60.5,
            tells: "red jacket");
        await LookAsync(FollowRig.Nobody, readAt: 74, aiEndsAt: 76, quietAt: 69, tells: "didn't see which way");
        // Long enough for any maybe that still waits for its minute. Then the watch tells all it has, and ends.
        await PassAsync(until: 140);
        rig.Follow.Rig.Watch.HearTheEnd();
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Rig.Watch.Condition is WatchCondition.Off, "The end");
        NoteTold();

        TestContext.Out.WriteLine(string.Join('\n', _told));
        Assert.Multiple(() =>
        {
            Assert.That(walkedOut.Where(line => line.Contains("went")),
                Is.EqualTo(new[] { "They went to the right.", "They went to the left." }));
            Assert.That(Lines().Count(line => line.Contains("went to the left")), Is.EqualTo(2));
            Assert.That(Lines().Single(line => line.Contains("black hoodie is gone")),
                Does.Not.Contain("didn't see"));
            Assert.That(Lines()[^1], Is.EqualTo("They are gone. I didn't see which way they went."));
        });

        // A look at the photo of now, which is read and weighed as late as it was, and the last that is told by then.
        async Task LookAsync(string reading, double readAt, double aiEndsAt, double quietAt, string tells)
        {
            var (isRead, hasEnded) = (new TaskCompletionSource(), new TaskCompletionSource());
            var (isOfIt, before) = (false, shown);
            // The last looks after the movement before may still go on. They end at once, or this one would wait.
            rig.Follow.ShowBy(async () =>
            {
                if (!IsOfIt()) return before;

                await isRead.Task;
                return reading;
            });
            rig.Follow.Rig.Model = async (_, stop) =>
            {
                if (isOfIt) await hasEnded.Task.WaitAsync(stop);
                rig.Follow.Rig.Turn.TryConclude(Finding.NothingNew, "", stop);
            };
            finder.Boxes = Find();
            // A movement gets fast photos of its own only once those of the one before are over, and read.
            if (_isQuiet) bursts++;
            await rig.Follow.Rig.UntilAsync(() => rig.Ends.Count == bursts, "Their end");
            rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
            rig.Follow.Rig.MoveAfterSeconds(0);
            await rig.Follow.Rig.UntilAsync(() => rig.Follow.Story.Pace.Burst is not null, "The photos");
            _isQuiet = false;
            await PassAsync(until: Math.Min(quietAt, readAt));
            if (quietAt < readAt) GoQuiet();
            await PassAsync(until: readAt);
            isRead.SetResult();
            await PassAsync(until: aiEndsAt);
            if (quietAt > readAt) GoQuiet();
            hasEnded.SetResult();
            await UntilToldAsync(tells);
            shown = reading;

            // Once a look of this movement is asked about, every later one is too.
            bool IsOfIt() => isOfIt |= rig.Follow.Story.Pace.Burst is not null;
        }

        async Task UntilToldAsync(string words)
        {
            await rig.Follow.Rig.UntilAsync(() => rig.Follow.Steps.Any(line => line?.Contains(words) is true), words);
            NoteTold();
        }

        void GoQuiet()
        {
            // The pause that runs now is the first of three.
            lastPause = rig.Follow.Rig.Clock.CountSet(second) + 2;
            rig.Follow.Rig.Watch.Hear(SensorsNow.Nothing);
            _isQuiet = true;
        }

        async Task PassAsync(double until)
        {
            for (; _second < until; _second += 0.5)
            {
                finder.Boxes = Find();
                var (clock, takenAt) = (rig.Follow.Rig.Clock, rig.Follow.Rig.Clock.GetUtcNow());
                if (_isQuiet)
                {
                    // The photos end once the sensors were asked three times and the queue has no more, so the clock
                    // waits until both wait for it.
                    await rig.Follow.Rig.UntilAsync(() => rig.Follow.Story.Pace.Burst is null ||
                            (clock.Runs(halfSecond) && (clock.Runs(second) || clock.CountSet(second) >= lastPause)),
                        "The next pause");
                    clock.Advance(halfSecond);
                }
                else
                {
                    await rig.TakeAsync(1);
                    // The finder looks beside the stream, and has to see them at this very place.
                    await rig.Follow.Rig.UntilAsync(() => book.ListFound().Any(one => one.At == takenAt), "The find");
                }

                // The watch tells beside all this, and what it has to tell by now gets the time for it.
                await Task.Delay(TimeSpan.FromMilliseconds(20));
                NoteTold();
            }
        }

        void NoteTold() => _told.AddRange(rig.Follow.Steps.Skip(_told.Count).Select(line => (_second, line ?? "")));
    }

    private List<string> Lines() => [.. _told.Select(one => one.Line)];

    private SpottedBox[] Find() =>
    [
        .. new[] { First, Second }.Select(way => way.Last(place => place.From <= _second).Left).OfType<double>()
            .Select(left => JudgeRig.Person with { Area = new ViewArea(left, 0.38, 0.09, 0.5) })
    ];
}
