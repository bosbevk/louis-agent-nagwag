using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.Tests.Clocks;

namespace Nagwag.Devices.Service.Tests.Camera.Watching;

/// <summary>
/// A watch's lease on a clock a test moves, with short ways to notice somebody, to ask, and to say what came of it.
/// </summary>
internal sealed class WatchScene
{
    /// <summary>How often a program asks.</summary>
    public static readonly TimeSpan TwoSeconds = TimeSpan.FromSeconds(2);

    /// <summary>A cool camera in a state that allows photos.</summary>
    public static readonly WatchConditions Cool = HeatOf(WarmthStage.Normal, null);

    /// <summary>A camera its heat has slowed.</summary>
    public static readonly WatchConditions Warm = HeatOf(WarmthStage.Slowed, PartReason.Overheated);

    /// <summary>A camera its heat has stopped.</summary>
    public static readonly WatchConditions Hot = HeatOf(WarmthStage.Stopped, PartReason.Overheated);

    // What the heat sensor's driver would count, and whether its last word was a no.
    private long _heatMovements;
    private bool _wasHeatQuiet;

    /// <summary>A lease nobody has asked for.</summary>
    public WatchScene() => Lease = new WatchLease(Clock);

    /// <summary>The clock, which stands still until a test moves it.</summary>
    public SteppedClock Clock { get; } = new();

    /// <summary>The lease.</summary>
    public WatchLease Lease { get; }

    /// <summary>What an answer says, without its time.</summary>
    public static (WatchState State, WatchReason? Reason) Said(WatchReply reply) => (reply.State, reply.Reason);

    /// <summary>This stage of heat for this reason, in a state that allows photos.</summary>
    public static WatchConditions HeatOf(WarmthStage stage, PartReason? reason) =>
        new(new CameraHeatReply(stage, reason, LastStop: null, SeesTheCameraOff: true), IsAllowedByState: true);

    /// <summary>A program asks, and the Eye looks at once.</summary>
    public WatchReply Ask(WatchConditions now)
    {
        Lease.Renew();
        return Lease.Look(now);
    }

    /// <summary>
    /// One reading of the two sensors, each none when its word doesn't count. The heat sensor counts a movement when it
    /// says yes after a no, as its driver does.
    /// </summary>
    public void See(bool? radar, bool? heat)
    {
        if (heat is true && _wasHeatQuiet) _heatMovements++;
        _wasHeatQuiet = heat is { } said ? !said : _wasHeatQuiet;

        var radarHalf = radar is { } byRadar ? new RadarReading(byRadar, byRadar ? 3 : 0) : null;
        var heatHalf = heat is { } byHeat ? new HeatReading(byHeat) : null;
        Lease.Read(new PresenceReply(radarHalf, heatHalf, [], [], []), _heatMovements);
    }

    /// <summary>The heat sensor's line rises again, before any reading says that it was quiet.</summary>
    public void RiseAgain(bool? heat = true)
    {
        _heatMovements++;
        See(radar: false, heat);
    }

    /// <summary>The radar notices a new movement after both were quiet, and the heat sensor doesn't.</summary>
    public void Notice()
    {
        See(radar: false, heat: false);
        See(radar: true, heat: false);
    }

    /// <summary>Both sensors notice something.</summary>
    public void NoticeByBoth() => See(radar: true, heat: true);

    /// <summary>
    /// Asks for the watch now and every two seconds, for this long, with the sensors saying this each time, and gives
    /// how long the camera was open.
    /// </summary>
    public TimeSpan AskFor(TimeSpan time, bool radar = false, bool heat = false, WatchConditions? now = null)
    {
        var open = TimeSpan.Zero;
        var said = Ask(now ?? Cool);
        for (var passed = TimeSpan.Zero; passed < time; passed += TwoSeconds)
        {
            if (said.State is WatchState.Open) open += TwoSeconds;
            Clock.Advance(TwoSeconds);
            See(radar, heat);
            said = Ask(now ?? Cool);
        }

        return open;
    }
}
