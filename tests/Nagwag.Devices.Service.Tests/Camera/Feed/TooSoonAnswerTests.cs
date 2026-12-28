using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Tests.Gate.Failures;

namespace Nagwag.Devices.Service.Tests.Camera.Feed;

/// <summary>
/// A picture over MCP from a camera that its heat has slowed down. Who asks too soon hears how many seconds are left,
/// and nothing is held against the camera for it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public class TooSoonAnswerTests
{
    /// <summary>How long a slowed camera rests between two photos.</summary>
    private static readonly TimeSpan Rest = TimeSpan.FromSeconds(10);

    /// <summary>What a camera that is too warm to be open says of itself.</summary>
    private static readonly PartHealth Slowed =
        new(DevicePart.CameraModule, PartCondition.Degraded, PartReason.Overheated);

    /// <summary>
    /// Somebody asks every second from the start's photo on. Each answer has one second less and is no failure of the
    /// camera, and the tenth second brings the photo.
    /// </summary>
    [Test]
    public async Task ASlowedCamera_AnswersTheSecondsLeft_AndIsNotMarkedDownForIt()
    {
        await using var rig = await OpenCameraRig.AtRestAsync();
        rig.WarmThePi(70);
        await rig.Register.RefreshAsync(CancellationToken.None);
        int linesBefore = (await rig.ReadLogAsync()).Count;

        List<CallToolResult> answers = [];
        for (int asked = 0; asked < 10; asked++)
        {
            answers.Add(await rig.CaptureAsync());
            rig.Clock.Advance(TimeSpan.FromSeconds(1));
        }

        var afterTheAnswers = rig.Module;
        LogEntry[] warnings =
            [.. (await rig.ReadLogAsync()).Skip(linesBefore).Where(line => line.Level >= LogLevel.Warning)];
        int stillsBefore = rig.Stills.StillsStarted;
        var atTenSeconds = await rig.CaptureAsync();
        rig.Clock.Advance(TimeSpan.FromMinutes(1));
        await rig.Register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(answers.Select(TextOf), Is.EqualTo(Enumerable.Range(1, 10).Reverse().Select(TooSoon)));
            Assert.That(answers.Select(answer => answer.IsError), Is.All.True);
            Assert.That(afterTheAnswers, Is.EqualTo(Slowed));
            Assert.That(warnings.Select(line => line.Text), Is.Empty);
            Assert.That((stillsBefore, rig.Stills.StillsStarted), Is.EqualTo((0, 1)));
            Assert.That(atTenSeconds.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1), TextOf(atTenSeconds));
            Assert.That((rig.Module, rig.Driver.IsTrialDue), Is.EqualTo((Slowed, false)), "a minute on");
        });
    }

    /// <summary>
    /// A caller waits for a picture as the camera turns warm, in the middle of its pictures or before its first one.
    /// They hear the ten seconds and no still is started. The camera is slowed and never marked down, and one still
    /// comes ten seconds later.
    /// </summary>
    [Test]
    public async Task ACallerWhoWaitedAsItTurnedWarm_HearsTheTenSeconds([Values] bool isBeforeTheFirstPicture)
    {
        await using var rig = await OpenCameraRig.AtRestAsync();
        Task opening = Task.CompletedTask;
        if (isBeforeTheFirstPicture)
        {
            opening = rig.Hardware.OpenAsync(CancellationToken.None);
            await rig.Port.OpenedAsync(2).WaitAsync(OpenCameraRig.Patience);
        }
        else
            await rig.OpenAsync();
        int waited = rig.CallersWaited;
        var capture = rig.CaptureAsync();
        await rig.AnotherCallerWaitsAsync(waited);

        rig.WarmThePi(70);
        rig.Clock.Advance(OpenCameraRig.Pace);
        var answer = await capture;
        await opening.WaitAsync(OpenCameraRig.Patience).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await rig.Hardware.CloseAsync().WaitAsync(OpenCameraRig.Patience);
        await rig.Register.RefreshAsync(CancellationToken.None);
        var (module, stillsBefore) = (rig.Module, rig.Stills.StillsStarted);
        rig.Clock.Advance(Rest);
        var later = await rig.CaptureAsync();

        Assert.Multiple(() =>
        {
            Assert.That(answer.IsError, Is.True);
            Assert.That(TextOf(answer), Is.EqualTo(TooSoon(10)));
            Assert.That(module, Is.EqualTo(Slowed));
            Assert.That(later.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1), TextOf(later));
            Assert.That((stillsBefore, rig.Stills.StillsStarted), Is.EqualTo((0, 1)));
            Assert.That(rig.Driver.IsTrialDue, Is.False);
        });
    }

    /// <summary>What a caller hears who asks this many seconds too soon, while nothing moves.</summary>
    private static string TooSoon(int secondsLeft) =>
        $"""
        The camera takes fewer pictures for now: it is too warm, or can't tell how warm it is. No picture was taken.
        All callers together get at most one picture every 60 seconds.
        Seconds left before it takes the next one: {secondsLeft}. If it takes none then either, stop asking and say so.
        """;

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text))
            .ReplaceLineEndings("\n");
}
