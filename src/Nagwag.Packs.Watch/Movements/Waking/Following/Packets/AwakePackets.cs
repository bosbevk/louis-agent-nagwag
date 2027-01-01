using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;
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

    /// <summary>What runs the bursts; none with neither the Eye's fast photos nor a detector for asked ones.</summary>
    private readonly PacketRunner? _runner;

    /// <summary>What follows the Eye's own photos; none where they aren't used.</summary>
    private readonly StreamedPacketWatch? _streamed;

    private readonly WakeLimits _limits;

    private readonly StoryLook? _story;

    /// <summary>Knows when the look's photo is asked for.</summary>
    private readonly PhotoLock _hold;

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
        (_clock, _quiet, _teller, _story, _hold) = (clock, quiet, teller, parts.Story, parts.Hold);
        _ending = CancellationTokenSource.CreateLinkedTokenSource(stop);
        _limits = limits;
        parts.Passed.WhenLost = (during, losses) =>
        {
            parts.Log.Bursts.WriteLost(during.At, losses);
            foreach (var loss in losses) parts.Host.TellLost(loss);
        };
        // With photos at a pace of their own, the camera has no room for a burst's.
        if (parts.Story is not { } story || limits.PhotoEvery != TimeSpan.Zero) return;
        if (parts.Stream is { } source && limits.FastPhotos)
            _streamed = new StreamedPacketWatch(parts, story, source, action, limits, clock);
        if (FindRun(story, _streamed) is { } run) _runner = new PacketRunner(run, story.Pace, parts.Log, _ending.Token);

        // The Eye's own photos of every half second go before the ones that are asked for one at a time.
        Func<PacketOffer, CancellationToken, BurstRun>? FindRun(StoryLook looks,
            StreamedPacketWatch? streamed) => parts switch
            {
                _ when streamed is not null => streamed.Begin,
                { PacketInput: { } input } when !limits.FastPhotos =>
                    Whole(new DesktopPacketWatch(parts, looks, input, action, limits, clock)),
                _ => null
            };

        // Its few packets are read while it takes them, so it ends as one.
        static Func<PacketOffer, CancellationToken, BurstRun> Whole(DesktopPacketWatch watch) =>
            (offer, ending) => BurstRun.Whole(watch.RunAsync(offer, ending));
    }

    /// <summary>Done once nothing of a burst runs any more, after the end.</summary>
    public Task Ended => _runner?.Ended ?? Task.CompletedTask;

    /// <summary>Whether a model reads a set of the Eye's fast photos now, or one waits for it.</summary>
    public bool IsReading => _streamed is { IsReading: true };

    /// <summary>Takes in the sensor status, remembering even a brief gap while an event was in progress.</summary>
    public void Hear(SensorsNow now)
    {
        if (_runner is not null && now is not SensorsNow.Notices) Interlocked.Increment(ref _sensorStops);
        _teller.Signs.Hear(now);
        if (now is SensorsNow.Notices) GoOn();
    }

    /// <summary>
    /// Has the Eye's camera go on while it is still open, unless it is quiet or nothing can be paid. Whoever comes just
    /// after the last one has photos then, however long the turn before lasts.
    /// </summary>
    private void GoOn()
    {
        if (_streamed is not { } streamed || _ending.IsCancellationRequested) return;

        // The count first, so quiet that comes from here on is seen by it.
        var (changes, hushed) = (_quiet.Changes, _quiet.Hushed);
        if (_quiet.IsNow || _teller.Money.IsOutOfCredit) return;

        streamed.GoOn(changes, hushed, _ending.Token);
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
        // Quiet's count comes first, so whatever is asked for from here on is seen by it.
        var quietChanges = _quiet.Changes;
        var packetQuiet = _quiet.Hushed;
        var eventAt = _clock.GetTimestamp();
        var wasRefused = runner.IsRefused;
        // Fast photos also begin at a later look, so an Eye that didn't allow them is asked again while somebody stays.
        if (sensorEvent || (_limits.FastPhotos && Notices()))
            (story.PhotoLanded, _hold.WhenUnderWay) = (LeaveForABurst, AskAhead);
        try
        {
            await look();
        }
        finally
        {
            (story.PhotoLanded, _hold.WhenUnderWay) = (null, null);
        }

        // A look that quiet broke off says nothing of the money.
        if (wasRefused && !_teller.LastFailed && !packetQuiet.IsCancellationRequested) runner.NoteAnswered();

        // Quiet asked for right before the look began has its token already behind it, so it is asked by itself.
        bool MayBegin() => !_quiet.IsNow && _quiet.Changes == quietChanges && !_teller.Money.IsOutOfCredit;

        /// <summary>Has the Eye open its camera for the burst that this look's photo is likely to begin.</summary>
        void AskAhead()
        {
            if (MayBegin() && !runner.IsRefused && Notices())
                _streamed?.AskAhead(quietChanges, packetQuiet, _ending.Token);
        }

        /// <summary>Leaves the still, unless quiet was asked for or nothing can be paid.</summary>
        void LeaveForABurst(EyePhoto photo)
        {
            if (!MayBegin()) return;

            var offer = new PacketOffer(photo, new BurstStills(photo, _clock, packetQuiet), movementAt, eventAt,
                () => Volatile.Read(ref _sensorStops) != sensorStops || !Notices(), () => _teller.Signs.Sensors,
                packetQuiet, quietChanges)
            {
                Visit = story.Judge?.Visit
            };
            runner.Offer(offer);
        }
    }

    /// <summary>Whether a sensor notices something now.</summary>
    private bool Notices() => _teller.Signs.Sensors is SensorsNow.Notices;
}
