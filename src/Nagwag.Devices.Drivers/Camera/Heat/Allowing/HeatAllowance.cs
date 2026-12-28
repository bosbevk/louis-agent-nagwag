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
    /// Whether a camera that may take no photo for anybody may take one now for itself, the cooling photo, to read how
    /// warm it is.
    /// </summary>
    public bool IsCoolingPhotoDue { get; private init; }

    /// <summary>
    /// Whether the next try of a camera that only fails must wait first, since nothing says how warm its tries make it.
    /// </summary>
    public bool IsTryHeldBack { get; private init; }

    /// <summary>
    /// Whether it may take the photo of a start or a trial, which goes to nobody: one that it may take for a caller
    /// too, unless its tries are held back, or its cooling photo.
    /// </summary>
    public bool MayProveItself => MayTryAStill || IsCoolingPhotoDue;

    /// <summary>
    /// How long it rests after one photo before the next: a while when it is slowed, and not at all when it is cool.
    /// </summary>
    public TimeSpan RestBetweenPhotos =>
        MayTakeStills && !MayStayOpen ? HeatLimits.RestBetweenSlowedPhotos : TimeSpan.Zero;

    /// <summary>The camera module's health, as far as the heat goes.</summary>
    public PartHealth Health { get; private init; }

    /// <summary>Whether it may take a photo now that isn't its cooling photo.</summary>
    private bool MayTryAStill => MayTakeStills && !IsTryHeldBack;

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
    /// What this heat allows now, the cooling photo of a stopped camera too, and whether one that only fails must wait
    /// before its next try. A stop that nobody can see the end of says so beside its reason.
    /// </summary>
    public static HeatAllowance ReadFrom(CameraHeat heat)
    {
        var allowed = ForStage(heat.JudgeNow());
        if (allowed.MayTakeStills) return allowed with { IsTryHeldBack = heat.HoldsBackATry };

        // It comes back only once it was seen off for a while, which a switch that can't be read never shows.
        var stopped = allowed with { IsCoolingPhotoDue = heat.IsCoolingPhotoDue };
        return heat.SeesTheCameraOff ? stopped : stopped with { Health = UnseenHealthOf(stopped.Health) };
    }

    /// <summary>
    /// What to tell whoever asked for more than this. A camera that may still take single stills works and is only held
    /// back, and one that may take none, or whose next try must wait, refuses as the part that is down, with all that
    /// its health says.
    /// </summary>
    public Exception Refusal() => MayTryAStill || Health.Reason is not { } reason
        ? CameraHeldBackException.CreateKeptClosed()
        : new PartFailedException(DevicePart.CameraModule, reason, beside: Health.Beside);

    /// <summary>A stopped camera's health, with what else is wrong: nobody can see whether it is off.</summary>
    private static PartHealth UnseenHealthOf(PartHealth stopped) =>
        new(stopped.Part, stopped.Condition, stopped.Reason, PartReason.CameraOffUnseen);

    /// <summary>One photo at a time, for this reason. The Eye watches on.</summary>
    private static HeatAllowance SingleStills(PartReason reason) => new(mayStayOpen: false, mayTakeStills: true,
        new PartHealth(DevicePart.CameraModule, PartCondition.Degraded, reason));

    /// <summary>No photo at all, for this reason.</summary>
    private static HeatAllowance Nothing(PartReason reason) => new(mayStayOpen: false, mayTakeStills: false,
        new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, reason));
}
