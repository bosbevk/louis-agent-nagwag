using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Events.Opened;

/// <summary>
/// Each event the camera opens is one line on the log, for a person counting what it noticed: the id, the state it was
/// noticed in and the sensors that did. Nothing later in the event's life writes it again.
/// </summary>
public sealed class EventOpenedLineTests
{
    /// <summary>What every such line begins with.</summary>
    private const string Opened = "The camera opened event ";

    private LedgerDrive _drive = null!;

    /// <summary>A camera waiting in Watching, which has written nothing yet.</summary>
    [SetUp]
    public void SetUp() => _drive = LedgerDrive.Watching();

    /// <summary>The state's lease goes with the test.</summary>
    [TearDown]
    public void TearDown() => _drive.Dispose();

    /// <summary>An event noticed in Watching by one sensor names that state and that sensor alone.</summary>
    [TestCase(DevicePart.Radar, "radar")]
    [TestCase(DevicePart.HeatSensor, "heat_sensor")]
    public void AnEventInWatching_IsOneLine_NamingItsSensor(DevicePart sensor, string named)
    {
        var id = _drive.Wake(new Sighting(ControllerRig.NineAtNight, [sensor], Visit: 1));

        Assert.That(_drive.Logger.Lines, Is.EqualTo(new[]
        {
            (LogLevel.Information, $"The camera opened event {id} in Watching, noticed by {named}.")
        }));
    }

    /// <summary>An event noticed in Recovery by both sensors names that state and both, the radar first.</summary>
    [Test]
    public void AnEventInRecovery_IsOneLine_NamingBothSensors()
    {
        _drive.Wake();
        LoseIt();
        var before = _drive.Logger.Lines.Count;

        var byBoth = new Sighting(ControllerRig.NineAtNight, [DevicePart.Radar, DevicePart.HeatSensor], Visit: 2);
        var id = _drive.Wake(byBoth);

        Assert.That(_drive.Logger.Lines.Skip(before), Is.EqualTo(new[]
        {
            (LogLevel.Information, $"The camera opened event {id} in Recovery, noticed by radar, heat_sensor.")
        }));
    }

    /// <summary>An event that gets its turn later was opened long before, so its turn writes no second line.</summary>
    [Test]
    public void AnEventThatTakesItsTurnLater_KeepsItsOneLine()
    {
        var id = _drive.Wake();
        LoseIt();
        _drive.Feed(StateInput.ClearPeriodEnded());

        _drive.Outcome(id, OutcomeKind.Accepted);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(id), "It has its turn.");
            Assert.That(_drive.Logger.Lines.Select(line => line.Text), Is.EqualTo(new[]
            {
                $"The camera opened event {id} in Watching, noticed by radar."
            }));
        });
    }

    /// <summary>
    /// Somebody who stands there for a minute is one line, though the sensors say so again in each state the camera
    /// goes through meanwhile.
    /// </summary>
    [Test]
    public async Task SomebodyStandingThereForAMinute_IsOneLine()
    {
        await using var rig = new ControllerRig();
        await rig.StartWatchingAsync();
        var visit = await rig.WakeAsync(ControllerRig.Radar(4));

        await rig.AcceptAsync(visit);
        await rig.PassTimeAsync(TimeSpan.FromMinutes(1));

        // Whoever would write it, the ledger or the controller, it is the same line to whoever reads the log.
        var saidAgain = rig.SamplerLogger.Lines.Count(line => line.Text.Contains(PresenceChange.Sensed.Wire()));
        var opened = rig.LedgerLogger.Lines.Concat(rig.Logger.Lines)
            .Count(line => line.Text.StartsWith(Opened, StringComparison.Ordinal));
        Assert.Multiple(() =>
        {
            Assert.That(rig.States.Current, Is.EqualTo(Verification));
            Assert.That(saidAgain, Is.GreaterThan(1), "The sensors said it again.");
            Assert.That(opened, Is.EqualTo(1));
        });
    }

    /// <summary>What was sensed is lost before the board answers, so the camera recovers and the event waits.</summary>
    private void LoseIt() => _drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));
}
