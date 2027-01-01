using System.Text.Json;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Measuring;

namespace Nagwag.Devices.Contract.Tests.Kept;

/// <summary>
/// What is told of a photo, and of photos that are missing, says what isn't known instead of leaving it out, and is
/// refused when it can't be true.
/// </summary>
public class KeptFactsTests
{
    private static readonly StartName Start = StartName.New();
    private static readonly DateTimeOffset TakenAt = new(2026, 12, 31, 21, 30, 5, 500, TimeSpan.Zero);

    private static readonly StripReply NoStrip = StripReply.WithoutStrip(StripOutcome.NotPutOn);

    /// <summary>A photo's facts are written exactly so, and come back the same.</summary>
    [Test]
    public void Facts_AreWrittenAndReadBack()
    {
        var facts = new KeptFacts(new KeptNumber(Start, 7), TakenAt, 2550, 634_000, new MeasurementReply(true, 41.5),
            movement: 3, isLightSettled: true, new StripReply(StripOutcome.PutOn, 60, 1296));

        var json = JsonSerializer.Serialize(facts, KeptWire.Options);

        Assert.Multiple(() =>
        {
            Assert.That(json, Is.EqualTo(
                $$$"""
                {"number":{"start":"{{{Start}}}","place":7},"takenAtUtc":"2026-12-31T21:30:05.5Z",
                "ageMilliseconds":2550,"bytes":634000,"cameraCelsius":{"measured":true,"value":41.5},
                "movement":3,"isLightSettled":true,
                "strip":{"outcome":"put_on","stripRows":60,"photoRows":1296}}
                """.ReplaceLineEndings("")));
            Assert.That(JsonSerializer.Deserialize<KeptFacts>(json, KeptWire.Options), Is.EqualTo(facts));
        });
    }

    /// <summary>
    /// A temperature nobody could read, a movement nobody knows and a light that hadn't settled are each said, and come
    /// back as just that.
    /// </summary>
    [Test]
    public void WhatIsNotKnown_IsSaid()
    {
        var facts = new KeptFacts(new KeptNumber(Start, 7), TakenAt, 0, 1, new MeasurementReply(false, null),
            movement: null, isLightSettled: false, NoStrip);

        var json = JsonSerializer.Serialize(facts, KeptWire.Options);

        Assert.Multiple(() =>
        {
            Assert.That(json,
                Does.Contain("""{"measured":false,"value":null},"movement":null,"isLightSettled":false"""));
            Assert.That(JsonSerializer.Deserialize<KeptFacts>(json, KeptWire.Options), Is.EqualTo(facts));
        });
    }

    /// <summary>
    /// Facts that leave out the light, the age or the strip can't be read, and never count as a settled light, a photo
    /// of now or one with its strip on.
    /// </summary>
    [TestCase("isLightSettled")]
    [TestCase("ageMilliseconds")]
    [TestCase("strip")]
    public void FactsThatLeaveSomethingOut_AreRefused(string name)
    {
        var facts = new KeptFacts(new KeptNumber(Start, 7), TakenAt, 0, 1, new MeasurementReply(false, null),
            movement: null, isLightSettled: true, NoStrip);
        var written = JsonSerializer.SerializeToNode(facts, KeptWire.Options)!.AsObject();
        Assert.That(written.Remove(name), Is.True);
        var json = written.ToJsonString();

        Assert.That(() => JsonSerializer.Deserialize<KeptFacts>(json, KeptWire.Options),
            Throws.InstanceOf<JsonException>());
    }

    /// <summary>
    /// A photo of no bytes, a movement before the first and one taken later than now are nothing the Eye could tell of.
    /// </summary>
    [Test]
    public void FactsThatCannotBe_AreRefused()
    {
        var number = new KeptNumber(Start, 7);
        var unread = new MeasurementReply(false, null);

        Assert.Multiple(() =>
        {
            Assert.That(() => new KeptFacts(number, TakenAt, 0, 0, unread, null, true, NoStrip),
                Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => new KeptFacts(number, TakenAt, -1, 1, unread, null, true, NoStrip),
                Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => new KeptFacts(number, TakenAt, 0, 1, unread, 0, true, NoStrip),
                Throws.InstanceOf<ArgumentOutOfRangeException>());
        });
    }

    /// <summary>A gap counts both of its ends, and is written with the reason's own name.</summary>
    [Test]
    public void AGap_CountsBothEnds_AndTravels()
    {
        var gap = new KeptGap(new KeptNumber(Start, 5), new KeptNumber(Start, 8), GapReason.StripFailed);

        var json = JsonSerializer.Serialize(gap, KeptWire.Options);

        Assert.Multiple(() =>
        {
            Assert.That(gap.CountMissing(), Is.EqualTo(4));
            Assert.That(json, Does.EndWith("""
                                           "place":8},"reason":"strip_failed"}
                                           """));
            Assert.That(JsonSerializer.Deserialize<KeptGap>(json, KeptWire.Options), Is.EqualTo(gap));
        });
    }

    /// <summary>A gap that ends before it begins, or runs from one start into another, is refused.</summary>
    [Test]
    public void AGapThatCannotBe_IsRefused()
    {
        var fifth = new KeptNumber(Start, 5);

        Assert.Multiple(() =>
        {
            Assert.That(() => new KeptGap(fifth, new KeptNumber(Start, 4), GapReason.Heat), Throws.ArgumentException);
            Assert.That(() => new KeptGap(fifth, new KeptNumber(StartName.New(), 6), GapReason.Heat),
                Throws.ArgumentException);
        });
    }

    /// <summary>These are the names a program reads, and there is no reason without one.</summary>
    [Test]
    public void EveryReason_HasItsName() =>
        Assert.That(JsonSerializer.Serialize(Enum.GetValues<GapReason>(), KeptWire.Options), Is.EqualTo(
            """
            ["queue_full","too_old","too_large","strip_failed","strips_behind","camera_closed","camera_opening",
            "camera_failed","heat","reason_forgotten"]
            """.ReplaceLineEndings("")));
}
