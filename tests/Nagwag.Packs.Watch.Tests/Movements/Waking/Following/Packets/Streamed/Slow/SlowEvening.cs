using System.Collections.Concurrent;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Reading.Turns;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed.Slow;

/// <summary>
/// An evening with a photo every half second, played with a model that takes as long as the one on a laptop. It knows
/// how old each set was when its answer came.
/// </summary>
internal sealed class SlowEvening : IAsyncDisposable
{
    private static readonly TimeSpan Count = TimeSpan.FromSeconds(0.9);
    private static readonly TimeSpan Story = TimeSpan.FromSeconds(2.2);
    private static readonly TimeSpan Set = TimeSpan.FromSeconds(1.2);
    private static readonly TimeSpan Step = TimeSpan.FromSeconds(0.25);
    private static readonly TimeSpan HalfSecond = TimeSpan.FromSeconds(0.5);

    private readonly StreamRig _rig;
    private readonly SlowServer _server;
    private readonly HashSet<DateTimeOffset> _withSomebody = [];
    private readonly ConcurrentDictionary<WatchPhotoRead, TimeSpan> _ages = new();
    private PretendSpotter _finder = null!;

    /// <summary>One in which nothing moved yet.</summary>
    public SlowEvening()
    {
        _rig = new StreamRig(judge: awake =>
        {
            _finder = new PretendSpotter(awake.Clock);
            var book = new StillBook(_finder, new LocalTracker(new TrackLimits(), awake.Clock));
            return new PhotoJudge(book, SpotLimits.Default, new AwakeLog(awake.Log), awake.Clock);
        }, readsAll: true, asksHands: false, change: limits => limits with
        {
            NextLookAfter = TimeSpan.Zero,
            PacketWay = DoingWay.FilmStrip,
            PacketPhotos = 6
        });
        _server = new SlowServer(_rig.Follow.Rig.Clock);
        _rig.Follow.ShowInTurn([.. Enumerable.Repeat(AnswerAsync, 1000)]);
    }

    /// <summary>How old the newest photo of each set was when its answer came.</summary>
    public IReadOnlyList<TimeSpan> Ages => [.. _ages.Values.Order()];

    /// <summary>How many ordinary looks were asked about.</summary>
    public int Looks => _rig.Follow.Reader.Asks.Count(ask => ask.IsACount);

    /// <summary>When the photos with somebody were taken that no set had.</summary>
    public IReadOnlyList<DateTimeOffset> Missed =>
    [
        .. _withSomebody.Except(_rig.Packets
            .SelectMany(read => read.Action!.Prior.Select(frame => frame.Photo.TakenAt).Append(read.Photo.TakenAt))
            .OfType<DateTimeOffset>())
    ];

    /// <summary>Plays the evening to the last answer.</summary>
    /// <param name="photos">One letter for each photo, a 1 where somebody is on it.</param>
    /// <param name="movesEvery">How many photos lie between two movements the sensors notice.</param>
    public async Task PlayAsync(string photos, int movesEvery)
    {
        _rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        _rig.Follow.Rig.Move();
        await PassAsync(TimeSpan.FromSeconds(4));
        for (var photo = 0; photo < photos.Length; photo++)
        {
            if (photo % movesEvery == movesEvery - 1) _rig.Follow.Rig.Move();
            await TakeAsync(photos[photo] == '1');
        }

        _rig.Follow.Rig.Watch.Hear(SensorsNow.Nothing);
        for (var passed = 0; passed < 200 && _rig.Ends.Count == 0; passed++) await PassAsync(Step);
        await _rig.UntilEndsAsync(1);
    }

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => _rig.DisposeAsync();

    /// <summary>The Eye takes one photo, and half a second passes.</summary>
    private async Task TakeAsync(bool withSomebody)
    {
        var clock = _rig.Follow.Rig.Clock;
        await _rig.Follow.Rig.UntilAsync(() => clock.Runs(HalfSecond), "The pause of the queue's reader");
        if (withSomebody) _withSomebody.Add(clock.GetUtcNow());
        // The finder had the photo before this one by now, and sees this one once the queue is read.
        _finder.Boxes = withSomebody ? [JudgeRig.Person] : [];
        _rig.Queue.Take();
        await PassAsync(HalfSecond);
    }

    /// <summary>Lets this much time pass in small steps, and notes which answers came.</summary>
    private async Task PassAsync(TimeSpan time)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += Step)
        {
            _rig.Follow.Rig.Clock.Advance(Step);
            // What the time set going runs on threads of its own, which need this long or the model seems slower.
            await Task.Delay(TimeSpan.FromMilliseconds(60));
            foreach (var read in _rig.Packets)
                _ages.TryAdd(read, _rig.Follow.Rig.Clock.GetUtcNow() - read.Photo.TakenAt!.Value);
        }
    }

    /// <summary>What the model says, after as long as that kind of question takes it.</summary>
    private async Task<string> AnswerAsync()
    {
        var isASet = FirstInLine.Look is null;
        var isACount = _rig.Follow.Reader.Asks is [.., { IsACount: true }];
        await _server.AnswerAsync(isASet ? Set : isACount ? Count : Story);
        if (isASet) return PacketBurstRig.Sits;

        return _finder.Boxes.Count > 0 ? FollowRig.AMan() : FollowRig.Nobody;
    }
}
