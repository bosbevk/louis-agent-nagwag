using LouisAgent.Cli.Looks;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Opening;

/// <summary>
/// What the chat's card and its table say: whose chat it is, and how the Eye's camera is as far as the opening read it.
/// </summary>
public sealed class ChatLookTests
{
    /// <summary>The card names the program and what it is for, and claims no version or web address.</summary>
    [Test]
    public void TheCard_SaysWhoseChatItIs()
    {
        var look = ChatLook.Of(Read(PartHealth.Ok(DevicePart.CameraModule)));

        Assert.Multiple(() =>
        {
            Assert.That(look.Name, Is.EqualTo("louis-agent Eye"));
            Assert.That(look.Purpose, Is.EqualTo("A security camera you can talk to. Still being built."));
            Assert.That(look.Version, Is.Null);
            Assert.That(look.Address, Is.Null);
        });
    }

    /// <summary>
    /// The camera's row has the health's own word for it, coloured by whether it works.
    /// </summary>
    [TestCase(PartCondition.Ok, null, "ok", CliStatusLevel.Good)]
    [TestCase(PartCondition.Degraded, PartReason.NoResponse, "degraded", CliStatusLevel.Warning)]
    [TestCase(PartCondition.Unavailable, PartReason.NoResponse, "unavailable", CliStatusLevel.Bad)]
    public void TheCamera_HasARow(PartCondition condition, PartReason? reason, string word, CliStatusLevel level)
    {
        var look = ChatLook.Of(Read(new PartHealth(DevicePart.CameraModule, condition, reason)));

        var camera = new CliStatus("Camera", word)
        {
            Level = level,
            Note = "real"
        };
        Assert.That(look.Status, Is.EqualTo(new[] { camera }));
    }

    /// <summary>
    /// A camera that isn't there, or that nobody looks at, is not called real: its health says no more than that.
    /// </summary>
    [TestCase(PartCondition.NotFitted, PartReason.NotFitted, "not_fitted")]
    [TestCase(PartCondition.NotMonitored, PartReason.NoDriver, "not_monitored")]
    public void ACameraNobodySees_IsNotCalledReal(PartCondition condition, PartReason reason, string word)
    {
        var look = ChatLook.Of(Read(new PartHealth(DevicePart.CameraModule, condition, reason)));

        Assert.That(look.Status, Is.EqualTo(new[] { new CliStatus("Camera", word) }));
    }

    /// <summary>A pretend camera that works is never told as a real one.</summary>
    [Test]
    public void APretendCamera_IsCalledPretend()
    {
        var read = Read([DevicePart.CameraModule], PartHealth.Ok(DevicePart.CameraModule));

        Assert.That(ChatLook.Of(read).Status.Select(row => row.Note), Is.EqualTo(new[] { "pretend" }));
    }

    /// <summary>
    /// Nothing is claimed of a camera the opening knows nothing of: the health wasn't read, says nothing of it, or the
    /// Eye itself can't see it now.
    /// </summary>
    [Test]
    public void ACameraNotKnownAbout_HasNoRow()
    {
        var unseen = new MonitoringFault(MonitoringKind.HealthCheck, [DevicePart.CameraModule]);
        var health = new HealthReply(OperatingState.Watching, Readiness.Ready,
            [PartHealth.Ok(DevicePart.CameraModule)], null, [unseen], [], SwitchState.Off,
            NewestEvent: null, PiWarmth.Unread);

        Assert.Multiple(() =>
        {
            Assert.That(ChatLook.Of(HealthRead.Unread(new TimeoutException())).Status, Is.Empty);
            Assert.That(ChatLook.Of(Read(PartHealth.Ok(DevicePart.Radar))).Status, Is.Empty);
            Assert.That(ChatLook.Of(HealthRead.Of(health)).Status, Is.Empty);
        });
    }

    /// <summary>A read of an Eye with these parts, none of them pretend.</summary>
    private static HealthRead Read(params IReadOnlyList<PartHealth> parts) => Read([], parts);

    /// <summary>A read of an Eye with these parts, and these of them pretend.</summary>
    private static HealthRead Read(IReadOnlyList<DevicePart> pretend, params IReadOnlyList<PartHealth> parts)
    {
        var health = new HealthReply(OperatingState.Watching, Readiness.Ready, parts, null, [], pretend,
            SwitchState.Off, NewestEvent: null, PiWarmth.Unread);
        return HealthRead.Of(health);
    }
}
