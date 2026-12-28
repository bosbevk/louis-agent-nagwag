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

    private static readonly EventPhotoSwitch Off = new(IsOn: false, IsReadable: true);

    /// <summary>What is pretend is named, since nothing real can be seen there.</summary>
    [Test]
    public void APretendCamera_IsWatched_AndNamedAsPretend() =>
        Assert.That(Describe(Eye([DevicePart.CameraModule, DevicePart.Radar])), Is.EqualTo(
            $"{Watching}\nPretend, so nothing real happens there: camera, radar.\n{Goes}"));

    /// <summary>
    /// A real Eye with nothing wrong is watched, in two lines. Only a pretend camera or sensor is worth one of its own.
    /// </summary>
    [Test]
    public void ARealCamera_IsWatched_AndAPretendSpeakerIsNotSaid() =>
        Assert.That(Describe(Eye([DevicePart.Speaker])), Is.EqualTo($"{Watching}\n{Goes}"));

    /// <summary>The old name of the setting is told in one line, wherever photos go.</summary>
    [Test]
    public void TheOldNameOfTheSetting_IsTold([Values] bool goToTheAi) =>
        Assert.That(Describe(Eye([DevicePart.CameraModule]), goToTheAi, hasOldName: true).Split('\n')[^1], Is.EqualTo(
            "Pictures:GoToClaude has a new name: Pictures:GoToTheAi. " +
            "Only the new one counts, so take the old one away."));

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
    private static string Describe(HealthRead eye, bool goToTheAi = true, EventPhotoSwitch? photos = null,
        bool wakes = true, bool hasOldName = false) =>
        ChatOpening.Describe(eye, goToTheAi, photos ?? Off, EyeParts.Everything, new WakingHoles("a-model", "a-place"),
            wakes, hasOldName);

    /// <summary>An Eye with these pretend parts.</summary>
    private static HealthRead Eye(IReadOnlyList<DevicePart> pretend, OperatingState state = OperatingState.Watching,
        params PartHealth[] parts) =>
        HealthRead.Of(new HealthReply(state, Readiness.Ready, parts, null, [], pretend, SwitchState.Off,
            NewestEvent: null, PiWarmth.Unread));
}
