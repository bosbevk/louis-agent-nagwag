using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Camera.Heat.Allowing;

/// <summary>
/// What one stage of the camera's heat means to whoever uses the camera: whether it may stay open, whether it may take
/// a single still, how often, and what its health says meanwhile.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
internal sealed record HeatAllowance
{
    /// <summary>An answer that nobody but the table below makes.</summary>
    private HeatAllowance(bool mayStayOpen, bool mayTakeStills, PartHealth health) =>
        (MayStayOpen, MayTakeStills, Health) = (mayStayOpen, mayTakeStills, health);

    /// <summary>A camera that is cool enough for everything.</summary>
    public static HeatAllowance Everything { get; } =
        new(mayStayOpen: true, mayTakeStills: true, PartHealth.Ok(DevicePart.CameraModule));

    /// <summary>A camera that can't be closed, which may do nothing at all, however cool it is.</summary>
    public static HeatAllowance NothingWhileItWontClose { get; } = Nothing(PartReason.CannotClose);

    /// <summary>Whether the camera may be opened, and stay open.</summary>
    public bool MayStayOpen { get; }

    /// <summary>Whether it may take a photo at all.</summary>
    public bool MayTakeStills { get; }

    /// <summary>
    /// How long it rests after one photo before the next: a while when it is slowed, and not at all when it is cool.
    /// </summary>
    public TimeSpan RestBetweenPhotos =>
        MayTakeStills && !MayStayOpen ? HeatLimits.RestBetweenSlowedPhotos : TimeSpan.Zero;

    /// <summary>The camera module's health, as far as the heat goes.</summary>
    public PartHealth Health { get; }

    /// <summary>What this stage allows, or having none, while nobody can tell how warm the camera is.</summary>
    public static HeatAllowance ForStage(HeatStage? stage) => stage switch
    {
        HeatStage.Normal => Everything,
        null => SingleStills(PartReason.HeatUnread),
        HeatStage.Warm => SingleStills(PartReason.Overheated),
        HeatStage.BothLost => Nothing(PartReason.HeatUnread),
        HeatStage.Stopped => Nothing(PartReason.Overheated),
        _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, null)
    };

    /// <summary>
    /// What to tell whoever asked for more than this. A camera that may still take single stills works and is only held
    /// back, and one that may take none refuses as the part that is down.
    /// </summary>
    public Exception Refusal() => MayTakeStills || Health.Reason is not { } reason
        ? CameraHeldBackException.CreateKeptClosed()
        : new PartFailedException(DevicePart.CameraModule, reason);

    /// <summary>One photo at a time, for this reason. The Eye watches on.</summary>
    private static HeatAllowance SingleStills(PartReason reason) => new(mayStayOpen: false, mayTakeStills: true,
        new PartHealth(DevicePart.CameraModule, PartCondition.Degraded, reason));

    /// <summary>No photo at all, for this reason.</summary>
    private static HeatAllowance Nothing(PartReason reason) => new(mayStayOpen: false, mayTakeStills: false,
        new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, reason));
}
