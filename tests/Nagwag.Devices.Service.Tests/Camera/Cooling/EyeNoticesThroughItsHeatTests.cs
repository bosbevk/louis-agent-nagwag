using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Service.Tests.Camera.Cooling.Rigs;
using Nagwag.Devices.Service.Tests.Camera.Trials;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Events.InFault;

namespace Nagwag.Devices.Service.Tests.Camera.Cooling;

/// <summary>
/// The Eye as the program puts it together, with somebody walking past while its camera's heat slows it, stops it and
/// lets it come back. Heat costs it photos, never a movement.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
[NonParallelizable]
public sealed class EyeNoticesThroughItsHeatTests
{
    /// <summary>A Pi that is cool.</summary>
    private const double Cool = 40;

    /// <summary>A Pi that is warm enough to slow the camera.</summary>
    private const double Warm = 72;

    /// <summary>A Pi that is too hot for its camera.</summary>
    private const double TooHot = 75;

    /// <summary>How often somebody walks past in each stage.</summary>
    private const int Movements = 3;

    private static readonly TimeSpan InView = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Quiet = TimeSpan.FromMinutes(2);

    /// <summary>Long enough for the watch over the heat, and then the health checks, to hear of a change.</summary>
    private static readonly TimeSpan Heard = TimeSpan.FromMinutes(2);

    private static readonly PartHealth Slowed =
        new(DevicePart.CameraModule, PartCondition.Degraded, PartReason.Overheated);

    /// <summary>
    /// Cool, slowed, stopped with neither chip read, stopped too hot, and cool again: three movements in each are three
    /// events, and the sensors are read every half second all the way.
    /// </summary>
    [Test]
    public async Task EveryStageOfItsHeat_EachMovementIsAnEvent_AndNoReadingIsLost()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Cool);
        var (began, taken) = (eye.Now, eye.Presence.Taken);
        var well = PartHealth.Ok(DevicePart.CameraModule);
        await WalkPastAsync(eye, OperatingState.Watching, well);

        eye.Pi.Show(Warm);
        await eye.PassTimeAsync(Heard);
        await WalkPastAsync(eye, OperatingState.Watching, Slowed);

        // The Pi falls silent, and then a photo comes without the camera's own number.
        eye.Pi.Refuse();
        eye.Stills.SetSensorCelsius(null);
        await eye.AskForAPhotoAsync();
        await eye.PassTimeAsync(Heard);
        await WalkPastAsync(eye, OperatingState.Fault, TrialRig.Down(PartReason.HeatUnread));

        eye.Pi.Show(TooHot);
        await eye.PassTimeAsync(Heard);
        await WalkPastAsync(eye, OperatingState.Fault, TrialRig.Down(PartReason.Overheated));

        await CoolDownAsync(eye);
        await WalkPastAsync(eye, OperatingState.Watching, well);

        Assert.That(eye.Presence.Taken - taken, Is.EqualTo((eye.Now - began) / DeviceSteps.Length), "readings");
    }

    /// <summary>
    /// Somebody stands there as the camera turns warm, and two minutes on it is the same event, still driving the Eye.
    /// Nobody was said to be gone, or a second event would have opened for them.
    /// </summary>
    [Test]
    public async Task AnEventIsOn_AndTheCameraTurnsWarm_ItStaysOpen()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Cool);
        eye.Presence.Sense(ControllerRig.Radar(4));
        await eye.PassTimeAsync(InView);
        await eye.ReachesAsync(OperatingState.Detection);
        var opened = (await eye.PageAsync()).NewestEvent;

        eye.Pi.Show(Warm);
        await eye.PassTimeAsync(Heard);
        var page = await eye.PageAsync();

        Assert.Multiple(() =>
        {
            Assert.That(opened?.IsDriving, Is.True, "their event drove the Eye first");
            Assert.That((eye.Module, page.State), Is.EqualTo((Slowed, OperatingState.Detection)));
            Assert.That((page.NewestEvent?.EventId, page.NewestEvent?.IsDriving),
                Is.EqualTo((opened?.EventId, (bool?)true)), "the same event, still driving");
            Assert.That(OpenedEvents.LinesIn(eye.LedgerLogger), Has.Count.EqualTo(1), "events");
        });
    }

    /// <summary>
    /// Has somebody walk past three times, two quiet minutes after each. That must be three events, noticed in this
    /// state, with the camera's module still as this.
    /// </summary>
    private static async Task WalkPastAsync(EyeBesideAPi eye, OperatingState state, PartHealth module)
    {
        int before = OpenedEvents.LinesIn(eye.LedgerLogger).Count;
        for (int movement = 0; movement < Movements; movement++)
        {
            eye.Presence.Sense(ControllerRig.Radar(4));
            await eye.PassTimeAsync(InView);
            eye.Presence.Sense(ControllerRig.Nobody());
            await eye.PassTimeAsync(Quiet);
        }

        // The controller writes an event's line on a thread of its own, a moment after the reading.
        var stage = $"in {state}, the camera {module.Condition} for {module.Reason}";
        Assert.That(() => OpenedEvents.LinesIn(eye.LedgerLogger).Count - before,
            Is.EqualTo(Movements).After(2000, 10), $"events {stage}");

        var lines = OpenedEvents.LinesIn(eye.LedgerLogger).Skip(before).ToList();
        var ids = lines.Select(OpenedEvents.IdIn).ToList();
        Assert.Multiple(() =>
        {
            Assert.That((eye.Module, eye.State), Is.EqualTo((module, state)), $"still {stage}");
            Assert.That(ids, Is.Unique);
            Assert.That(lines, Is.EqualTo(ids.Select(id => OpenedEvents.LineOf(id, state))), stage);
        });
    }

    /// <summary>
    /// Shows both chips cool, then waits for the camera's own photo after its rest, and takes the one two minutes later
    /// that makes it cool again.
    /// </summary>
    private static async Task CoolDownAsync(EyeBesideAPi eye)
    {
        eye.Pi.Show(Cool);
        eye.Stills.SetSensorCelsius(Cool);
        await eye.PassTimeUntilAsync(eye.Stills.StillsStarted + 1, atMost: HeatLimits.RestAfterStop);
        await eye.ReachesAsync(OperatingState.Watching);

        await eye.PassTimeAsync(HeatLimits.CoolingTime);
        await eye.AskForAPhotoAsync();
        await eye.PassTimeAsync(Heard);
    }
}
