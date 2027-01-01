using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Service.FastPhotos.StayingOn;
using Nagwag.Devices.Service.Tests.Clocks;

namespace Nagwag.Devices.Service.Tests.FastPhotos.StayingOn;

/// <summary>When the camera may stay open with nobody noticed: by its setting, and only while it is cool.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class AlwaysOnCameraTests
{
    private readonly SteppedClock _clock = new();

    /// <summary>A cool camera is held as long as a silent owner may hold it, and never with the setting off.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public void ACoolCamera_IsHeld_OnlyWithTheSettingOn(bool isOn)
    {
        var hold = new AlwaysOnCamera(isOn, _clock).FindHold(Heat(WarmthStage.Normal));

        Assert.That(hold?.FindTimeLeft(_clock), Is.EqualTo(isOn ? OpenCameraLimits.LongestWithoutAWord : null));
    }

    /// <summary>
    /// After the heat slowed or stopped the camera it isn't held for the next thirty minutes, counted from the last
    /// look that still found it warm.
    /// </summary>
    [TestCase(WarmthStage.Slowed)]
    [TestCase(WarmthStage.Stopped)]
    public void AfterTheHeat_ItIsNotHeldForThirtyMinutes(WarmthStage stage)
    {
        var camera = new AlwaysOnCamera(isOn: true, _clock);
        var warm = camera.FindHold(Heat(stage, PartReason.Overheated));
        _clock.Advance(TimeSpan.FromMinutes(10));
        camera.FindHold(Heat(WarmthStage.Slowed, PartReason.Overheated));

        _clock.Advance(TimeSpan.FromMinutes(29.9));
        var before = camera.FindHold(Heat(WarmthStage.Normal));
        _clock.Advance(TimeSpan.FromMinutes(0.1));
        var after = camera.FindHold(Heat(WarmthStage.Normal));

        Assert.That((warm is null, before is null, after is null), Is.EqualTo((true, true, false)));
    }

    /// <summary>
    /// While nobody can tell how warm it is, the camera isn't held. That is no heat, so it is held again as soon as the
    /// driver lets it be open.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public void AHeatNobodyCanTell_HoldsNothing_AndOnlyWhileItLasts(bool hasAnAnswer)
    {
        var camera = new AlwaysOnCamera(isOn: true, _clock);

        var unread = camera.FindHold(hasAnAnswer ? Heat(WarmthStage.Slowed, PartReason.HeatUnread) : null);
        var readAgain = camera.FindHold(Heat(WarmthStage.Normal));

        Assert.That((unread is null, readAgain is null), Is.EqualTo((true, false)));
    }

    /// <summary>What the heat lets the camera do, and why.</summary>
    private static CameraHeatReply Heat(WarmthStage stage, PartReason? reason = null) =>
        new(stage, reason, LastStop: null, SeesTheCameraOff: true);
}
