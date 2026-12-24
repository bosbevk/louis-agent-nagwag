using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Presence.Wiring;
using NUnit.Framework.Interfaces;
using static Nagwag.Devices.Drivers.IntegrationTests.Presence.Bench.BenchPresenceRig;

namespace Nagwag.Devices.Drivers.IntegrationTests.Presence.Bench;

/// <summary>
/// No case passes over a presence pin that couldn't be read, and each one writes down what the two sensors say, for the
/// person who knows the scene. The driver here is the real one, over pretend lines and a radar that sends nothing.
/// </summary>
[Category("Integration")]
public sealed class BenchPresencePinsTests
{
    private const string HeatSensorUnread = "heat_sensor_line_unreadable";
    private const string RadarUnread = "radar_line_unreadable";

    private static readonly PresenceWiringOptions Wiring = new();

    private BenchCaseScene _scene = null!;

    /// <summary>Every node of the sensors is there and free.</summary>
    [SetUp]
    public void SetTheScene()
    {
        _scene = new BenchCaseScene();
        _scene.Planted.Write("dev/serial0", "");
    }

    /// <summary>The planted nodes go.</summary>
    [TearDown]
    public void ClearTheScene() => _scene.Dispose();

    /// <summary>
    /// A pin that can't be read fails the case by its own name, whether or not the radar is to be heard, and the check
    /// never runs. A missing radar isn't waited for first, or it would get the blame.
    /// </summary>
    [Test]
    public async Task APinThatCantBeRead_FailsTheCase([Values(HeatSensorUnread, RadarUnread)] string unread,
        [Values] bool radarIsHeard)
    {
        bool isTheHeatSensors = unread == HeatSensorUnread;
        var lines = SetTheStage(radarIsHeard, TimeProvider.System);
        lines.Line(isTheHeatSensors ? Wiring.HeatSensorPin : Wiring.RadarOutPin).FailReads();
        bool isChecked = false;

        var result = await _scene.RunAsync<StagedPresenceRig>(_ =>
        {
            isChecked = true;
            return Task.CompletedTask;
        });

        result.AssertFailedSaying("the qualification of StagedPresenceRig failed",
            $"the pins couldn't all be read at the start: {unread}");
        Assert.That(result.Message, Does.Not.Contain(isTheHeatSensors ? RadarUnread : HeatSensorUnread));
        Assert.That((isChecked, lines.Disposals), Is.EqualTo((false, 1)));
    }

    /// <summary>With neither pin readable, the failure names them both.</summary>
    [Test]
    public async Task TwoPinsThatCantBeRead_AreBothNamed()
    {
        var lines = SetTheStage(radarIsHeard: false, TimeProvider.System);
        lines.Line(Wiring.HeatSensorPin).FailReads();
        lines.Line(Wiring.RadarOutPin).FailReads();

        var result = await _scene.RunAsync<StagedPresenceRig>();

        result.AssertFailedSaying($"the pins couldn't all be read at the start: {HeatSensorUnread}, {RadarUnread}");
    }

    /// <summary>
    /// What each sensor says at the start is in the case's output, with the time on the rig's clock. It is judged by
    /// nobody here, so a PIR that says someone passes as one that says nobody does.
    /// </summary>
    [TestCase(true, "someone")]
    [TestCase(false, "nobody")]
    public async Task WhatTheSensorsSayAtTheStart_IsWrittenDown(bool pirIsHigh, string heatSensorSays)
    {
        _scene.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 22, 18, 30, 0, TimeSpan.Zero));
        var lines = SetTheStage(radarIsHeard: false, _scene.Clock);
        lines.Line(Wiring.RadarOutPin).Set(high: true);
        lines.Line(Wiring.HeatSensorPin).Set(pirIsHigh);

        var result = await _scene.RunAsync<StagedPresenceRig>();

        Assert.That(result.Status, Is.EqualTo(TestStatus.Passed), result.Message);
        Assert.That(result.Output, Does.Contain(
            $"2026-12-22T18:30:00.0000000Z said at the start: radar someone, heat_sensor {heatSensorSays}"));
    }

    /// <summary>Has the next rig be the real driver on this clock, over the pretend lines this gives.</summary>
    private static PretendSensorLines SetTheStage(bool radarIsHeard, TimeProvider clock)
    {
        var port = new PretendRadarPort();
        StagedPresenceRig.Current = new StagedPresenceRig.Stage
        {
            RadarIsHeard = radarIsHeard,
            Time = clock,
            MakeDriver = (lines, journal, time) => DriverRoles.Of(WireUp(lines, _ => port, journal, time))
        };
        return StagedPresenceRig.Current.Lines;
    }
}
