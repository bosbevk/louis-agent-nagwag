using Nagwag.Devices.Contract.Camera.Pictures;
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

    /// <summary>Each walk reaches the chat once, and who walked out isn't said to have gone unseen.</summary>
    [Test]
    public async Task EachWalk_IsToldOnce()
    {
        PretendSpotter finder = null!;
        await using var rig = new StreamRig(judge: awake =>
        {
            finder = new PretendSpotter(awake.Clock) { Boxes = Find() };
            var book = new StillBook(finder, new LocalTracker(new TrackLimits(), awake.Clock));
            return new PhotoJudge(book, SpotLimits.Default, new AwakeLog(awake.Log), awake.Clock);
        });
        rig.Follow.Show(FollowRig.AMan());
        await rig.MoveAsync();

        await PassAsync(until: 26);
        await LookAsync(FollowRig.AMan(like: 1, spot: "middle"), readAt: 35, aiEndsAt: 38, quietAt: 33.5);
        var walkedOut = Lines();
        await PassAsync(until: 48);
        await LookAsync(FollowRig.InAJacket("red", "waits", "standing", "middle", like: null), 61, 68, quietAt: 60.5);
        await LookAsync(FollowRig.Nobody, readAt: 74, aiEndsAt: 76, quietAt: 69);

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

        // A look at the photo of now, which is read and weighed as late as it was.
        async Task LookAsync(string reading, double readAt, double aiEndsAt, double quietAt)
        {
            var (isRead, hasEnded) = (new TaskCompletionSource(), new TaskCompletionSource());
            rig.Follow.ShowAfter(isRead.Task, reading);
            rig.Follow.Rig.Model = async (_, stop) =>
            {
                await hasEnded.Task.WaitAsync(stop);
                rig.Follow.Rig.Turn.TryConclude(Finding.NothingNew, "", stop);
            };
            finder.Boxes = Find();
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
            await Task.Delay(TimeSpan.FromMilliseconds(300));
            NoteTold();
        }

        void GoQuiet()
        {
            rig.Follow.Rig.Watch.Hear(SensorsNow.Nothing);
            _isQuiet = true;
        }

        async Task PassAsync(double until)
        {
            for (; _second < until; _second += 0.5)
            {
                finder.Boxes = Find();
                if (_isQuiet)
                    rig.Follow.Rig.Clock.Advance(TimeSpan.FromMilliseconds(500));
                else
                    await rig.TakeAsync(1);
                // The finder looks beside the stream, so it gets the time to see this very place.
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
