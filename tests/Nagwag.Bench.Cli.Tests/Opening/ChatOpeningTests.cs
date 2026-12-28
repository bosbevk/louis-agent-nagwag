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
    private const string Goes = "Photos go to a-model.";

    private static readonly EventPhotoSwitch Off = new(IsOn: false, IsReadable: true);

    /// <summary>A real Eye with nothing wrong says two lines, and the camera's own reason it can't look.</summary>
    [Test]
    public void APretendCamera_IsWatched_AndNamedAsPretend() =>
        Assert.That(Describe(Eye([DevicePart.CameraModule, DevicePart.Radar])), Is.EqualTo(
            $"{Watching}\nPretend, so nothing real happens there: camera, radar.\n{Goes}"));

    /// <summary>Only a pretend camera or sensor is worth a line.</summary>
    [Test]
    public void APretendSpeakerAlone_IsNotSaid()
    {
        var eye = Eye([DevicePart.Speaker], cameraReal: true);

        Assert.That(Describe(eye), Is.EqualTo($"I don't look by myself with this camera yet. Your Eye is on.\n{Goes}"));
    }

    /// <summary>A real part that is broken is named, and a state of fault is said.</summary>
    [Test]
    public void WhatIsWrong_IsSaid()
    {
        PartHealth broken = new(DevicePart.Radar, PartCondition.Unavailable, PartReason.BadReadings);
        var eye = Eye([DevicePart.CameraModule], state: OperatingState.Fault, parts: broken);

        Assert.That(Describe(eye), Is.EqualTo(
            $"{Watching}\nSomething is wrong with: radar.\nThe Eye is in fault.\n" +
            $"Pretend, so nothing real happens there: camera.\n{Goes}"));
    }

    /// <summary>Off, or unable to look, the first line says so instead.</summary>
    [TestCase(false, true, "I'm not watching by myself. Your Eye is on.")]
    [TestCase(true, false, "I can't look until you turn on Pictures:GoToClaude. Your Eye is on.")]
    public void WhereItDoesNotWatch_TheFirstLineSaysSo(bool wakes, bool goToClaude, string first)
    {
        var said = Describe(Eye([DevicePart.CameraModule]), goToClaude, wakes: wakes);

        Assert.That(said.Split('\n')[0], Is.EqualTo(first));
        Assert.That(said.Contains(Goes), Is.EqualTo(goToClaude));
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
            "The Eye didn't answer when I asked how it is (TimeoutException), so I haven't started.\n" +
            "Check that it's on, or that the tunnel to it is open, and start me again.\n" +
            "The pretend Eye, from the repository's root:\n" +
            "  dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard\n" +
            "The tunnel to the Eye on the bench:\n" +
            "  ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:5100:127.0.0.1:5100 nagwag-eye@nagwag-eye.local\n" +
            "How to do both is in docs/guides/ask-the-eye-from-a-terminal.md."));
        Assert.That(ChatOpening.FindWhyNoStart(address, Eye([])), Is.Null);
        // With no address to ask at, the framework's own words say what is wrong with it.
        Assert.That(ChatOpening.FindWhyNoStart(null, unread), Is.Null);
    }

    /// <summary>The start's lines for this Eye.</summary>
    private static string Describe(HealthRead eye, bool goToClaude = true, EventPhotoSwitch? photos = null,
        bool wakes = true) =>
        ChatOpening.Describe(eye, goToClaude, photos ?? Off, EyeParts.Everything, "a-model", wakes);

    /// <summary>An Eye with these pretend parts.</summary>
    private static HealthRead Eye(IReadOnlyList<DevicePart> pretend, bool cameraReal = false,
        OperatingState state = OperatingState.Watching, params PartHealth[] parts) =>
        HealthRead.Of(new HealthReply(state, Readiness.Ready, parts, null, [],
            cameraReal ? [.. pretend.Where(part => part != DevicePart.CameraModule)] : pretend, SwitchState.Off,
            NewestEvent: null, PiWarmth.Unread));
}
