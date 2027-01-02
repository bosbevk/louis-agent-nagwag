using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.FastPhotos;

/// <summary>
/// What comes before any watch, asked anew each time: what the camera's heat allows, and whether the Eye's state lets
/// a photo be asked for at all.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
internal sealed class EyeConditions(
    IReportsWarmth? warmth, HealthRegister register, CameraStates states, CallPermissions permissions)
{
    /// <summary>Whether the state the Eye is in now lets a watch have photos, by the gate's own table.</summary>
    public bool IsAllowedNow => Allows(states.Current);

    /// <summary>What holds at this moment in this state.</summary>
    public WatchConditions ReadIn(OperatingState state) => new(FindHeat(), Allows(state));

    /// <summary>How warm the camera's chip is, or not measured when nobody can tell.</summary>
    public Measurement ReadCameraCelsius()
    {
        try
        {
            var chip = warmth?.ReadWarmth().Temperatures.FirstOrDefault(one => one.Of is Thermometer.CameraChip);
            return chip?.Celsius.Value is { } celsius ? Measurement.Of(celsius) : Measurement.NotMeasured;
        }
        catch (Exception)
        {
            // A photo is no worse for a thermometer that fails, and its heat is then told as not measured.
            return Measurement.NotMeasured;
        }
    }

    /// <summary>What the heat leaves the camera free to do, or none when nobody can tell.</summary>
    private CameraHeatReply? FindHeat()
    {
        if (warmth is null) return FindHeatByHealth();

        try
        {
            return warmth.ReadWarmth().Camera;
        }
        catch (Exception)
        {
            // A driver that can't say how warm its camera is counts as one that is too hot.
            return null;
        }
    }

    /// <summary>
    /// The heat of a camera that watches none, as the pretend one, by its health, which a test sets. Unavailable for
    /// another reason is no heat, so its opening fails and is told as that.
    /// </summary>
    private CameraHeatReply? FindHeatByHealth()
    {
        var module = register.Parts.SingleOrDefault(health => health.Part is DevicePart.CameraModule);
        if (module is null) return null;

        var isHeat = module.Reason is PartReason.Overheated or PartReason.HeatUnread;
        return (isHeat, module.Condition) switch
        {
            (true, PartCondition.Degraded) => ReplyOf(WarmthStage.Slowed, module.Reason),
            (true, _) => ReplyOf(WarmthStage.Stopped, module.Reason),
            _ => ReplyOf(WarmthStage.Normal, null)
        };
    }

    /// <summary>This stage as a driver would tell it, with no stop known.</summary>
    private static CameraHeatReply ReplyOf(WarmthStage stage, PartReason? reason) =>
        new(stage, reason, LastStop: null, SeesTheCameraOff: false);

    /// <summary>Whether this state lets a watch have photos.</summary>
    private bool Allows(OperatingState state) => permissions.Allows(state, DeviceAction.CameraWatch);
}
