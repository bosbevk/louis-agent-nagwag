using System.Text.Json;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Opening;

/// <summary>
/// The few lines a person is told before their first question: whether the program watches, what is broken or pretend,
/// and where photos go. The rest goes to the log.
/// </summary>
public sealed class ChatOpeningTests
{
    private const string Watching = "I'm watching. Your Eye is on.";
    private const string Goes = "Photos go to a-model at a-place.";

    private const string NobodyToNotice =
        "I can't notice anybody: this Eye has no working sensors. Your Eye is on.";

    private static readonly EventPhotoSwitch Off = new(IsOn: false, IsReadable: true);

    /// <summary>With a pretend camera the whole Eye is called pretend, and no list of parts stands on screen.</summary>
    [Test]
    public void APretendCamera_IsWatched_AndTheEyeCalledPretend() =>
        Assert.That(Describe(Eye([DevicePart.CameraModule, DevicePart.Radar])), Is.EqualTo(
            $"{Watching}\nThis is a pretend Eye.\n{Goes}"));

    /// <summary>
    /// A real Eye with nothing wrong is watched, in two lines. Any other pretend part is left to the log.
    /// </summary>
    [Test]
    public void APretendPartBesideARealCamera_IsNotSaid() =>
        Assert.That(Describe(Eye([DevicePart.Speaker])), Is.EqualTo($"{Watching}\n{Goes}"));

    /// <summary>Beside a real camera, one pretend sensor of the two is named in a line.</summary>
    [TestCase(DevicePart.Radar, "Its radar is pretend.")]
    [TestCase(DevicePart.HeatSensor, "Its motion sensor is pretend.")]
    public void APretendSensorBesideARealCamera_IsNamed(DevicePart pretend, string named) =>
        Assert.That(Describe(Eye([pretend])), Is.EqualTo($"{Watching}\n{named}\n{Goes}"));

    /// <summary>With a real camera and no sensor that works, the first line never says it watches.</summary>
    [TestCase(PartCondition.NotFitted, PartReason.NotFitted)]
    [TestCase(PartCondition.Unavailable, PartReason.BadReadings)]
    public void WithNoWorkingSensor_ItDoesNotSayItWatches(PartCondition radar, PartReason why)
    {
        var eye = Eye([DevicePart.HeatSensor], parts: new PartHealth(DevicePart.Radar, radar, why));

        Assert.That(Describe(eye).Split('\n')[0], Is.EqualTo(NobodyToNotice));
    }

    /// <summary>Both pretend beside a real camera notice nobody; a pretend camera leaves all as it was.</summary>
    [Test]
    public void TwoPretendSensors_CountOnlyBesideAPretendCamera()
    {
        DevicePart[] sensors = [DevicePart.HeatSensor, DevicePart.Radar];

        Assert.That(Describe(Eye(sensors)).Split('\n')[0], Is.EqualTo(NobodyToNotice));
        Assert.That(Describe(Eye([DevicePart.CameraModule, .. sensors])).Split('\n')[0], Is.EqualTo(Watching));
    }

    /// <summary>The old name of the setting at true is for the log, and never on the screen.</summary>
    [Test]
    public void TheOldNameOfTheSetting_IsForTheLog([Values] bool goToTheAi)
    {
        var eye = Eye([DevicePart.CameraModule]);

        Assert.That(Describe(eye, goToTheAi), Does.Not.Contain("GoToClaude"));
        Assert.That(ChatOpening.DescribeRest(eye, Off, EyeParts.Everything, hasOldName: true), Does.EndWith(
            "Pictures:GoToClaude has a new name: Pictures:GoToTheAi. " +
            "Only the new one counts, so take the old one away."));
    }

    /// <summary>A real part that is broken is named, and a state of fault is said.</summary>
    [Test]
    public void WhatIsWrong_IsSaid()
    {
        PartHealth broken = new(DevicePart.Radar, PartCondition.Unavailable, PartReason.BadReadings);
        var eye = Eye([DevicePart.CameraModule], state: OperatingState.Fault, parts: broken);

        Assert.That(Describe(eye), Is.EqualTo(
            $"{Watching}\nSomething is wrong with: radar.\nThe Eye is in fault.\nThis is a pretend Eye.\n{Goes}"));
    }

    /// <summary>Off, or unable to look, the first line says so instead.</summary>
    [TestCase(false, true, "I'm not watching by myself. Your Eye is on.")]
    [TestCase(true, false, "I can't look until you turn on Pictures:GoToTheAi. Your Eye is on.")]
    public void WhereItDoesNotWatch_TheFirstLineSaysSo(bool wakes, bool goToTheAi, string first)
    {
        var said = Describe(Eye([DevicePart.CameraModule]), goToTheAi, wakes: wakes);

        Assert.That(said.Split('\n')[0], Is.EqualTo(first));
        Assert.That(said.Contains(Goes), Is.EqualTo(goToTheAi));
    }

    /// <summary>A switch nobody can read is still said on the screen.</summary>
    [Test]
    public void ASwitchNobodyCanRead_IsSaid()
    {
        var unread = new EventPhotoSwitch(IsOn: false, IsReadable: false);

        Assert.That(Describe(Eye([DevicePart.CameraModule]), photos: unread, wakes: false), Does.Contain(
            "Photos don't open by themselves here: I can't read that switch, Pictures:OpenByThemselves."));
    }

    /// <summary>What the screen leaves out is kept for the log.</summary>
    [Test]
    public void TheRest_IsKeptForTheLog() =>
        Assert.That(ChatOpening.DescribeRest(Eye([DevicePart.Speaker]), Off, new EyeParts([EyePart.HeatCamera])),
            Is.EqualTo(
                "Pretend, so nothing real happens there: speaker. The Eye is in watching. " +
                "Not here yet: heat camera. Photos don't open by themselves here: that switch is off."));

    /// <summary>An Eye that didn't answer is never taken for one with motors, nor for one without.</summary>
    [Test]
    public void AnEyeThatDidntAnswer_StopsTheStart()
    {
        var unread = HealthRead.Unread(new TimeoutException());
        var address = new Uri("http://127.0.0.1:5100/mcp");

        Assert.That(ChatOpening.FindWhyNoStart(address, unread), Is.EqualTo(
            "Your Eye isn't on. Switch it on and start me again."));
        Assert.That(ChatOpening.FindWhyNoStart(address, HealthRead.Unread(new JsonException())), Is.EqualTo(
            "Your Eye answered with something I don't understand, so I haven't started. " +
            "Update the Eye or this program, and start me again."));
        Assert.That(ChatOpening.FindWhyNoStart(address, Eye([])), Is.Null);
        // With no address to ask at, the framework's own words say what is wrong with it.
        Assert.That(ChatOpening.FindWhyNoStart(null, unread), Is.Null);
    }

    /// <summary>The start's lines for this Eye.</summary>
    private static string Describe(HealthRead eye, bool goToTheAi = true, EventPhotoSwitch? photos = null,
        bool wakes = true) =>
        ChatOpening.Describe(eye, goToTheAi, photos ?? Off, EyeParts.Everything, new WakingHoles("a-model", "a-place"),
            wakes);

    /// <summary>An Eye with these pretend parts.</summary>
    private static HealthRead Eye(IReadOnlyList<DevicePart> pretend, OperatingState state = OperatingState.Watching,
        params PartHealth[] parts) =>
        HealthRead.Of(new HealthReply(state, Readiness.Ready, parts, null, [], pretend, SwitchState.Off,
            NewestEvent: null, PiWarmth.Unread));
}
