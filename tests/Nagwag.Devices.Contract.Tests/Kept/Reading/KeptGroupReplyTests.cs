using System.Text.Json;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Kept.Reading;
using Nagwag.Devices.Contract.Measuring;

namespace Nagwag.Devices.Contract.Tests.Kept.Reading;

/// <summary>What one read of a watch's photos tells is written exactly so on both sides.</summary>
public sealed class KeptGroupReplyTests
{
    private static readonly StartName Start = StartName.New();

    /// <summary>A photo, a gap, how far the read came and what is held are written, and read back the same.</summary>
    [Test]
    public void AGroup_IsWrittenAndReadBack()
    {
        var takenAt = new DateTimeOffset(2026, 12, 31, 21, 30, 5, 500, TimeSpan.Zero);
        var facts = new KeptFacts(Number(1), takenAt, 40, 9, new MeasurementReply(true, 41.5), movement: 3, true,
            new StripReply(StripOutcome.PutOn, 60, 1296));
        var gap = new KeptGap(Number(2), Number(3), GapReason.CameraFailed);
        var reply = new KeptGroupReply(Start, [facts], [gap], Number(3), Number(1));

        var json = JsonSerializer.Serialize(reply, WatchWire.Options);
        var back = JsonSerializer.Deserialize<KeptGroupReply>(json, WatchWire.Options)!;

        Assert.That(json, Is.EqualTo(
            $$$"""
            {"start":"{{{Start}}}","pictures":[{"number":{"start":"{{{Start}}}","place":1},
            "takenAtUtc":"2026-12-31T21:30:05.5Z","ageMilliseconds":40,"bytes":9,
            "cameraCelsius":{"measured":true,"value":41.5},"movement":3,"isLightSettled":true,
            "strip":{"outcome":"put_on","stripRows":60,"photoRows":1296}}],
            "gaps":[{"first":{"start":"{{{Start}}}","place":2},"last":{"start":"{{{Start}}}","place":3},
            "reason":"camera_failed"}],
            "readUpTo":{"start":"{{{Start}}}","place":3},"firstHeld":{"start":"{{{Start}}}","place":1}}
            """.ReplaceLineEndings("")));
        Assert.That(back.Pictures.Single(), Is.EqualTo(facts));
        Assert.That(back.Gaps.Single(), Is.EqualTo(gap));
        Assert.That((back.Start, back.ReadUpTo, back.FirstHeld), Is.EqualTo((Start, Number(3), Number(1))));
    }

    /// <summary>A list with an empty place in it is refused, since nobody can tell which photo that is.</summary>
    [TestCase("""{"start":"START","pictures":[null],"gaps":[],"readUpTo":null,"firstHeld":null}""")]
    [TestCase("""{"start":"START","pictures":[],"gaps":[null],"readUpTo":null,"firstHeld":null}""")]
    public void AnEmptyPlaceInAList_IsRefused(string json)
    {
        var text = json.Replace("START", Start.ToString());

        Assert.That(() => JsonSerializer.Deserialize<KeptGroupReply>(text, WatchWire.Options),
            Throws.InstanceOf<ArgumentException>().Or.InstanceOf<JsonException>());
    }

    /// <summary>The answer to a program that asks for a watch travels the same way, by the names it promises.</summary>
    [Test]
    public void AWatchReply_IsWrittenByItsNames()
    {
        var since = new DateTimeOffset(2026, 12, 31, 21, 0, 0, TimeSpan.Zero);
        var reply = new WatchReply(WatchState.NotAllowed, WatchReason.OneSensorAlone, since);

        var json = JsonSerializer.Serialize(reply, WatchWire.Options);

        Assert.That(json, Is.EqualTo(
            """{"state":"not_allowed","reason":"one_sensor_alone","sinceUtc":"2026-12-31T21:00:00Z"}"""));
        Assert.That(JsonSerializer.Deserialize<WatchReply>(json, WatchWire.Options), Is.EqualTo(reply));
    }

    /// <summary>The number at this place of the one start here.</summary>
    private static KeptNumber Number(long place) => new(Start, place);
}
