using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets;

/// <summary>
/// Connects the desktop packet bursts to the ordinary watch: which look may start one, and what ends it. The watch
/// never waits for a burst.
/// </summary>
internal sealed class AwakePackets
{
    private readonly TimeProvider _clock;
    private readonly Quietness _quiet;
    private readonly AwakeTeller _teller;
    private readonly CancellationTokenSource _ending;

    /// <summary>What runs the bursts; none where nothing hands the watch a detector.</summary>
    private readonly PacketRunner? _runner;

    private readonly StoryLook? _story;

    private int _sensorStops;

    /// <summary>One whose bursts can run from now on.</summary>
    /// <param name="parts">What the waking works with.</param>
    /// <param name="limits">What the bursts may use.</param>
    /// <param name="clock">The time.</param>
    /// <param name="quiet">Whether the person asked for quiet.</param>
    /// <param name="teller">What knows what the sensors say, and how the last look ended.</param>
    /// <param name="action">Reads the packets.</param>
    /// <param name="stop">The end of the chat.</param>
    public AwakePackets(AwakeParts parts, WakeLimits limits, TimeProvider clock, Quietness quiet, AwakeTeller teller,
        VisitAction action, CancellationToken stop)
    {
        (_clock, _quiet, _teller, _story) = (clock, quiet, teller, parts.Story);
        _ending = CancellationTokenSource.CreateLinkedTokenSource(stop);
        // With photos at a pace of their own, the camera has no room for a burst's.
        if (parts is not { PacketInput: { } input, Story: { } story } || limits.PhotoEvery != TimeSpan.Zero) return;

        var watch = new DesktopPacketWatch(parts, story, input, action, limits, clock);
        _runner = new PacketRunner(watch.RunAsync, story.Pace, parts.Log, _ending.Token);
    }

    /// <summary>Done once nothing of a burst runs any more, after the end.</summary>
    public Task Ended => _runner?.Ended ?? Task.CompletedTask;

    /// <summary>Takes in the sensor status, remembering even a brief gap while an event was in progress.</summary>
    public void Hear(SensorsNow now)
    {
        if (_runner is not null && now is not SensorsNow.Notices) Interlocked.Increment(ref _sensorStops);
        _teller.Signs.Hear(now);
    }

    /// <summary>Nobody looks any more, so no burst goes on or begins.</summary>
    public void End() => _ = _ending.CancelAsync();

    /// <summary>
    /// Has the ordinary look, and leaves its still for a burst as soon as it lands, when the event allows one.
    /// </summary>
    /// <param name="movementAt">When the movement began that the look is for.</param>
    /// <param name="sensorEvent">Whether a sensor asked for the look.</param>
    /// <param name="look">The look.</param>
    public async Task FollowAsync(DateTimeOffset movementAt, bool sensorEvent, Func<Task> look)
    {
        if (_runner is not { } runner || _story is not { } story)
        {
            await look();
            return;
        }

        var sensorStops = Volatile.Read(ref _sensorStops);
        var eventAt = _clock.GetTimestamp();
        var packetQuiet = _quiet.Hushed;
        var wasRefused = runner.IsRefused;
        if (sensorEvent) story.PhotoLanded = LeaveForABurst;
        try
        {
            await look();
        }
        finally
        {
            story.PhotoLanded = null;
        }

        // A look that quiet broke off says nothing of the money.
        if (wasRefused && !_teller.LastFailed && !packetQuiet.IsCancellationRequested) runner.NoteAnswered();

        /// <summary>Leaves the still, unless quiet was asked for or nothing can be paid.</summary>
        void LeaveForABurst(EyePhoto photo)
        {
            // Quiet asked for right before the look began has its token already behind it, so it is asked by itself.
            if (_quiet.IsNow || _teller.Money.IsOutOfCredit) return;

            var offer = new PacketOffer(photo, new BurstStills(photo, _clock), movementAt, eventAt,
                () => Volatile.Read(ref _sensorStops) != sensorStops ||
                      _teller.Signs.Sensors is not SensorsNow.Notices, packetQuiet)
            {
                Visit = story.Judge?.Visit
            };
            runner.Offer(offer);
        }
    }
}
