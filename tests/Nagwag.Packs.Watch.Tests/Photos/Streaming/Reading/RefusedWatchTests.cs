using System.Text.Json;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Kept.Reading;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Photos.Streaming.Reading;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Photos.Streaming.Reading;

/// <summary>Each time the Eye keeps its camera closed for a watch, the log says why, in the Eye's own codes.</summary>
public sealed class RefusedWatchTests
{
    /// <summary>The same no has a line each time, and an open camera has none.</summary>
    [Test]
    public void EachNo_IsWritten_WithItsStateAndReason()
    {
        var log = new KeptLog<RefusedWatchTests>();
        var alone = AnswerWith(WatchState.NotAllowed, WatchReason.OneSensorAlone);

        StreamTrouble?[] troubles = [Read(alone, log), Read(alone, log), Read(AnswerWith(WatchState.Open, null), log)];

        const string line = "The Eye holds no camera open for a photo every half second now. " +
                            "Its state: not_allowed. Its reason: one_sensor_alone.";
        Assert.That(troubles, Is.EqualTo(new StreamTrouble?[]
            { StreamTrouble.NotAllowed, StreamTrouble.NotAllowed, null }));
        Assert.That(log.Lines.Select(written => written.Text), Is.EqualTo(new[] { line, line }));
    }

    /// <summary>An ask that the Eye's gate didn't let in has no state, so its code is written.</summary>
    [TestCase(ToolRefusal.StateRefused, "state_refused")]
    [TestCase(null, "no code")]
    public void AnAskTheGateKeepsOut_IsWritten_WithItsCode(ToolRefusal? code, string written)
    {
        var log = new KeptLog<RefusedWatchTests>();

        var trouble = Read(StagedCamera.RefusalWith(code), log);

        Assert.That((trouble, log.Lines.Single().Text), Is.EqualTo((StreamTrouble.NotAllowed,
            $"The Eye didn't let in the ask for a photo every half second. It said: {written}.")));
    }

    private static StreamTrouble? Read(CallToolResult answer, KeptLog<RefusedWatchTests> log) =>
        EyeWatchLine.TroubleIn(answer, new WatchLog(log));

    private static CallToolResult AnswerWith(WatchState state, WatchReason? reason)
    {
        var reply = new WatchReply(state, reason, DateTimeOffset.UnixEpoch);
        return new CallToolResult { StructuredContent = JsonSerializer.SerializeToElement(reply, WatchWire.Options) };
    }
}
