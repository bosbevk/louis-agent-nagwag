using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Events.InFault;

namespace Nagwag.Devices.Service.Tests.Camera.Trials.Returns;

/// <summary>
/// A camera that fails at every photo and works again at once, on the whole service with somebody there all along. Its
/// own rest before each trial bounds how often it comes back, and so how many events one visit can make.
/// </summary>
[NonParallelizable]
public sealed class FailingPhotosTests
{
    /// <summary>
    /// How long the camera goes on so. It is bounded by time, since a number of rounds makes the same number of events
    /// with a rest and without one.
    /// </summary>
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);

    /// <summary>One reading of the sensors.</summary>
    private static readonly TimeSpan OneReading = TimeSpan.FromMilliseconds(500);

    /// <summary>In five minutes the camera comes back at least five times, and makes at most 21 events.</summary>
    [Test]
    public async Task FiveMinutesOfPhotosThatFail_BringItBack_AndMakeAtMostTwentyOneEvents()
    {
        await using var scenario = await TrialScenario.InWatchingAsync();
        scenario.Presence.Sense(ControllerRig.Radar(4));
        var end = scenario.Clock.GetUtcNow() + FiveMinutes;

        var returns = 0;
        await FailTheNextPhotoAsync(scenario);
        while (await ComesBackBeforeAsync(scenario, end))
        {
            returns++;
            await FailTheNextPhotoAsync(scenario);
        }

        var opened = OpenedEvents.LinesIn(scenario.LedgerLogger).Count;
        TestContext.Out.WriteLine($"{returns} returns and {opened} events.");
        Assert.Multiple(() =>
        {
            Assert.That(returns, Is.GreaterThanOrEqualTo(5), "returns from Fault");
            Assert.That(opened, Is.AtMost(21), "events opened");
        });
    }

    /// <summary>
    /// The next reading notices whoever stands there, the photo asked for then fails, and the camera is in Fault with
    /// its module mended already.
    /// </summary>
    private static async Task FailTheNextPhotoAsync(TrialScenario scenario)
    {
        await scenario.PassTimeAsync(OneReading);
        await TrialRig.UntilAsync(() => scenario.State == OperatingState.Detection, "Somebody noticed in Watching");
        await scenario.FailAPictureAsync();
        await TrialRig.UntilAsync(() => scenario.State == OperatingState.Fault, "The camera's Fault");
    }

    /// <summary>
    /// Lets time pass until the camera's trial brings it back, or answers no when this moment comes first.
    /// </summary>
    private static async Task<bool> ComesBackBeforeAsync(TrialScenario scenario, DateTimeOffset end)
    {
        var before = scenario.Hardware.StillsStarted;
        while (scenario.Hardware.StillsStarted == before)
        {
            if (scenario.Clock.GetUtcNow() >= end)
                return false;
            await scenario.PassTimeAsync(OneReading);
        }

        // The clock stands still from the trial's still on, so the way back takes none of the five minutes. A reading
        // already under way may notice somebody before the test sees Watching.
        await TrialRig.UntilAsync(() => scenario.State is OperatingState.Watching or OperatingState.Detection,
            "The camera's return after its trial");
        return true;
    }
}
