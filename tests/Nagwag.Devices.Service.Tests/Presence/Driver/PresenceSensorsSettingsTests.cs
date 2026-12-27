using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Presence.Driver;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Presence.Driver;

/// <summary>
/// How the presence sensors' driver reads its wires, opens the radar's link again and gives a faulty sensor up are
/// settings, checked as the service starts, under the pretend sensors too.
/// </summary>
public sealed class PresenceSensorsSettingsTests
{
    /// <summary>
    /// A start with the wires looked at every fifth of a second is refused, saying which setting and what it may be.
    /// </summary>
    [Test]
    public async Task Start_WithTheWiresLookedAtEveryFifthOfASecond_IsRefused() =>
        Assert.That(await RefusalOfAStartAsync("--PresenceSensors:LinesPeriod=00:00:00.2"), Does.Contain(
            "PresenceSensors:LinesPeriod is 00:00:00.2000000, and for now it may only be 00:00:00.1000000."));

    /// <summary>
    /// .NET reads 24:00:00 as twenty-four days, so whoever writes a day that way is told what was read and what to
    /// write.
    /// </summary>
    [Test]
    public async Task ADayWrittenAsTwentyFourHours_IsRefused_SayingHowItWasRead() =>
        Assert.That(await RefusalOfAStartAsync("--PresenceSensors:FaultWindow=24:00:00"), Does.Contain(
            "PresenceSensors:FaultWindow is 24.00:00:00, and for now it may only be 1.00:00:00."));

    /// <summary>With no setting at all, the driver keeps to its own limits.</summary>
    [Test]
    public void TheDefaults_AreTheDriversOwnLimits() =>
        Assert.That(new PresenceSensorsOptions().ToLimits(), Is.EqualTo(PresenceLimits.Provisional));

    /// <summary>
    /// Each number, at a value of its own that the driver takes, comes out under its own name, so no two of them are
    /// ever swapped.
    /// </summary>
    [Test]
    public void EachNumber_ReachesTheLimitOfItsName()
    {
        var options = new PresenceSensorsOptions
        {
            LinesPeriod = TimeSpan.FromMilliseconds(70),
            LinkSilenceBound = TimeSpan.FromSeconds(5),
            FaultsToLatch = 3,
            FaultWindow = TimeSpan.FromDays(1),
            ReopenFirstDelay = TimeSpan.FromMilliseconds(400),
            ReopenMaxDelay = TimeSpan.FromSeconds(4),
            UnreadableNoteGap = TimeSpan.FromSeconds(20)
        };
        var own = PresenceLimits.Provisional;

        var limits = options.ToLimits();

        Assert.That(limits, Is.EqualTo(new PresenceLimits(linesPeriod: TimeSpan.FromMilliseconds(70),
            stuckHighBound: own.StuckHighBound, clearingHold: own.ClearingHold, faultsToLatch: 3,
            faultWindow: TimeSpan.FromDays(1), staleAge: own.StaleAge, refusedRunToFault: own.RefusedRunToFault,
            goodFramesToRecover: own.GoodFramesToRecover, crossCheckBound: own.CrossCheckBound,
            noOneDuration: own.NoOneDuration, reopenFirstDelay: TimeSpan.FromMilliseconds(400),
            reopenMaxDelay: TimeSpan.FromSeconds(4), heatLineStaleAge: own.HeatLineStaleAge,
            linkSilenceBound: TimeSpan.FromSeconds(5), sightingHold: own.SightingHold, lastingLow: own.LastingLow,
            unreadableNoteGap: TimeSpan.FromSeconds(20))));
    }

    /// <summary>All that was said as a camera with pretend sensors and this setting started.</summary>
    private static Task<string> RefusalOfAStartAsync(string setting) =>
        InMemoryDeviceHost.RefusalOfAStartAsync(CompleteCamera.Create(new PretendCamera(), setting));
}
