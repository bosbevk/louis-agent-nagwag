using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Service.FastPhotos.StayingOn;

/// <summary>
/// Whether the camera may stay open though nobody was noticed, so the next photo is never waited for. It says nothing
/// of which photos are kept.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class AlwaysOnCamera(bool isOn, TimeProvider clock)
{
    private SteadyMoment? _restsUntil;

    /// <summary>Whether the setting for it is on.</summary>
    public bool IsOn => isOn;

    /// <summary>
    /// How long after the heat last held the camera back it opens on a sign alone, so that it is cool when somebody
    /// comes.
    /// </summary>
    public static TimeSpan RestAfterHeat { get; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// The moment until which one look holds the camera open by what its heat allows now, or none when it may be open
    /// for a watch alone.
    /// </summary>
    public SteadyMoment? FindHold(CameraHeatReply? heat)
    {
        if (!isOn) return null;

        if (heat is { Stage: not WarmthStage.Normal, Reason: PartReason.Overheated })
            _restsUntil = SteadyMoment.After(RestAfterHeat, clock);
        if (heat is not { Stage: WarmthStage.Normal }) return null;
        if (_restsUntil?.FindTimeLeft(clock) > TimeSpan.Zero) return null;

        // As long as an owner may be silent, so a loop that hangs leaves no camera open.
        return SteadyMoment.After(OpenCameraLimits.LongestWithoutAWord, clock);
    }
}
