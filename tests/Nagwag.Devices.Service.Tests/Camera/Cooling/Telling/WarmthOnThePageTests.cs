using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Service.Tests.Camera.Cooling.Rigs;
using Nagwag.Devices.Service.Tests.Camera.Trials;

namespace Nagwag.Devices.Service.Tests.Camera.Cooling.Telling;

/// <summary>
/// The page of the whole Eye tells of the heat what its watch knows, and nobody who reads it waits for a thermometer or
/// moves a limit.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
[NonParallelizable]
public sealed class WarmthOnThePageTests
{
    /// <summary>A Pi that is cool.</summary>
    private const double Cool = 40;

    /// <summary>
    /// A camera that is broken from the start takes no photos, and its own line says so. The stage says only what the
    /// heat does, before the camera is mended and after, and no stop for heat is told that never was.
    /// </summary>
    [Test]
    public async Task BrokenAtItsStart_TheStageGoesByTheHeatAlone()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Cool, OperatingState.Fault, CameraCause.ExitFailed);
        var broken = TrialRig.Down(PartReason.HardwareFault);

        await eye.PassTimeAsync(TimeSpan.FromSeconds(10));
        var cool = await eye.PageAsync();
        eye.Pi.Refuse();
        await eye.PassTimeAsync(TimeSpan.FromSeconds(50));
        var unread = await eye.PageAsync();

        AssertItTells(cool, broken, WarmthStage.Normal, reason: null);
        Assert.That(cool.Warmth.Temperatures[0].Celsius.Value, Is.EqualTo(Cool));
        Assert.That(cool.Warmth.Temperatures[1].Missing, Is.EqualTo(MissingTemperature.Resting));
        AssertItTells(unread, broken, WarmthStage.Slowed, PartReason.HeatUnread);
        Assert.That(unread.Warmth.Temperatures[0].Missing, Is.EqualTo(MissingTemperature.Unreadable));

        // The camera's next try finds it mended. Both chips must then be cool for two minutes, and a photo says it of
        // the camera's.
        eye.Stills.Mend();
        eye.Pi.Show(Cool);
        await eye.PassTimeUntilAsync(eye.Stills.StillsStarted + 1, atMost: TimeSpan.FromSeconds(45));
        await eye.PassTimeAsync(HeatLimits.CoolingTime + HeatLimits.WatchPeriod);
        await eye.AskForAPhotoAsync();
        await eye.CheckTheModuleAsync();
        var mended = await eye.PageAsync();

        AssertItTells(mended, PartHealth.Ok(DevicePart.CameraModule), WarmthStage.Normal, reason: null);
    }

    /// <summary>
    /// The page comes at once while the Pi's thermometer hangs, with the number the last round read and its age. Asking
    /// for it reads no thermometer.
    /// </summary>
    [Test]
    public async Task AThermometerThatHangs_KeepsNobodyWaiting()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Cool);
        await eye.PassTimeAsync(TimeSpan.FromSeconds(8));
        int reads = eye.Pi.StartedReads;
        var hung = eye.Pi.HangRead();
        try
        {
            // The clock stands still, so a page that waited for a deadline would never come.
            HealthReply? page = null;
            Assert.That(async () => page = await eye.PageAsync(), Throws.Nothing, "the page came");

            var chip = page!.Warmth.Temperatures.Single(one => one.Of == Thermometer.PiChip);
            Assert.That((chip.Celsius.Value, page.Warmth.AnsweredAtUtc - chip.ReadAtUtc),
                Is.EqualTo(((double?)Cool, (TimeSpan?)TimeSpan.FromSeconds(8))));
            Assert.That(eye.Pi.StartedReads, Is.EqualTo(reads), "reads of the Pi's chip");
        }
        finally
        {
            hung.LetGo();
        }
    }

    /// <summary>
    /// An Eye given settings by the names of the limits tells the same six numbers, and the type that holds them can't
    /// be made or changed from outside.
    /// </summary>
    [Test]
    public async Task NobodyCanSetALimit()
    {
        string[] settings =
        [
            "--HeatLimits:Pi:Back=80", "--HeatLimits:Pi:Warm=85", "--HeatLimits:Pi:Stop=90",
            "--HeatLimits:Camera:Back=80", "--HeatLimits:Camera:Warm=85", "--HeatLimits:Camera:Stop=90"
        ];
        await using var eye = await EyeBesideAPi.StartAsync(Cool, settings: settings);

        var page = await eye.PageAsync();

        LimitsReply[] kept = [new(warmFrom: 70, stopFrom: 75, coolUnder: 65), new(48, 50, 45)];
        Assert.That(page.Warmth.Temperatures.Select(one => one.Limits), Is.EqualTo(kept));
        Assert.That(typeof(HeatLimits).GetConstructors(), Is.Empty, "a way to make other limits");
        Assert.That(typeof(HeatLimits).GetProperties().Where(limit => limit.CanWrite), Is.Empty, "a limit to write");
    }

    /// <summary>
    /// Holds what the page says of the camera's module, what it says the heat lets the camera do, and that it tells of
    /// no stop.
    /// </summary>
    private static void AssertItTells(HealthReply page, PartHealth module, WarmthStage stage, PartReason? reason)
    {
        Assert.That(page.Parts.Single(part => part.Part == DevicePart.CameraModule), Is.EqualTo(module));
        Assert.That(page.Warmth.Camera, Is.EqualTo(new CameraHeatReply(stage, reason, LastStop: null, true)));
    }
}
