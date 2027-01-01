using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Asking;

namespace Nagwag.Packs.Watch.Tests.Noticing.Asking;

/// <summary>
/// What the Eye's answer about its sensors is read as, up to what the listening makes of it. Even an error without
/// a code shows that the Eye is there, and an empty half is neither a yes nor a no.
/// </summary>
[TestFixture]
public sealed class PresenceAnswerTests
{
    /// <summary>A refusal by the Eye's state, and one by a change of it, are refusals, so never a silence.</summary>
    [TestCase("state_refused")]
    [TestCase("state_changed")]
    public async Task ARefusalByState_IsNoSilence(string code)
    {
        var refused = Error($$$"""{"nagwag/refusal":{"code":"{{{code}}}"}}""");
        await using var rig = AfterAReading(refused);

        rig.Pass(20);

        Assert.That(PresenceAnswer.ReadFrom(refused), Is.EqualTo(PresenceAnswer.Refused));
        Assert.That(rig.Told, Is.Empty);
    }

    /// <summary>
    /// Any other error is no reading, so five seconds after the last one it is told: with no code, as when both sensors
    /// are down or the call failed, with a code nobody knows, and with one that isn't text.
    /// </summary>
    [TestCase(null)]
    [TestCase("{}")]
    [TestCase("""{"nagwag/refusal":{"code":"too_soon"}}""")]
    [TestCase("""{"nagwag/refusal":{"code":"STATE_REFUSED"}}""")]
    [TestCase("""{"nagwag/refusal":{"code":7}}""")]
    [TestCase("""{"nagwag/refusal":"state_refused"}""")]
    public async Task AnErrorWithoutTheCode_IsNoReading(string? meta)
    {
        await using var rig = AfterAReading(Error(meta));

        rig.Pass(4.9);
        Assert.That(rig.Told, Is.Empty);

        rig.Pass(0.1);
        Assert.That(rig.Told, Is.EqualTo(new[] { new Notice.CantHear(ListeningRig.At(0), ListeningRig.Both) }));
    }

    /// <summary>A code beside a good answer changes nothing: it is a reading like any other.</summary>
    [Test]
    public void AGoodAnswerWithACode_IsAReading()
    {
        var answer = Answer("""{"radar":{"detected":false,"metres":0},"heat":{"detected":true}}""");
        answer.Meta = JsonNode.Parse("""{"nagwag/refusal":{"code":"state_refused"}}""")!.AsObject();

        Assert.That(PresenceAnswer.ReadFrom(answer), Is.EqualTo(new PresenceAnswer(MotionSensor: true, Radar: false)));
    }

    /// <summary>
    /// An empty half in the middle of one movement doesn't end it, as a no would, and doesn't begin one. When it stays
    /// empty the motion sensor can't be heard, though the Eye answers all the while.
    /// </summary>
    [Test]
    public async Task AnEmptyHeatHalf_IsNeitherYesNorNo()
    {
        var yes = PresenceAnswer.ReadFrom(
            Answer("""{"radar":{"detected":false,"metres":0},"heat":{"detected":true}}"""));
        var empty = PresenceAnswer.ReadFrom(Answer("""{"radar":{"detected":false,"metres":0},"heat":null}"""));
        await using var rig = new ListeningRig(now =>
            new Reply(now is 0 or 1 or 3 ? yes : empty, TimeSpan.Zero));

        rig.Pass(7.9);
        Notice movement = new Notice.Movement(ListeningRig.At(0), NoticingSensors.MotionSensor)
        {
            IsFromTheStart = true
        };
        Assert.That(rig.Told, Is.EqualTo(new[] { movement }));

        rig.Pass(0.1);
        Notice silence = new Notice.CantHear(ListeningRig.At(3), NoticingSensors.MotionSensor);
        Assert.That(rig.Told, Is.EqualTo(new[] { movement, silence }));
    }

    /// <summary>A radar that sees something and can't say how far is a yes all the same.</summary>
    [Test]
    public void ARadarWithNoDistance_StillSaysYes() =>
        Assert.That(PresenceAnswer.ReadFrom(Answer("""{"radar":{"detected":true,"metres":null},"heat":null}""")),
            Is.EqualTo(new PresenceAnswer(MotionSensor: null, Radar: true)));

    /// <summary>
    /// What isn't a whole reading is an error, never a no: a half with nothing in it or a word for its yes, a half that
    /// is missing or stands there twice, and something else altogether.
    /// </summary>
    [TestCase("""{"radar":null,"heat":{}}""")]
    [TestCase("""{"radar":null,"heat":{"detected":null}}""")]
    [TestCase("""{"radar":null,"heat":{"detected":"yes"}}""")]
    [TestCase("""{"radar":null}""")]
    [TestCase("""{"radar":null,"heat":{"detected":true},"heat":null}""")]
    [TestCase("[]")]
    public void WhatIsntAWholeReading_IsNever_ANo(string told) =>
        Assert.That(() => PresenceAnswer.ReadFrom(Answer(told)), Throws.InstanceOf<JsonException>());

    /// <summary>An answer in words alone is no reading either.</summary>
    [Test]
    public void AnAnswerInWordsAlone_IsNoReading()
    {
        var said = new TextContentBlock { Text = "Nobody is there." };

        Assert.That(PresenceAnswer.ReadFrom(new CallToolResult { Content = [said] }),
            Is.EqualTo(PresenceAnswer.Unread));
    }

    /// <summary>Every answer shows that the Eye is there, even when neither sensor can be read.</summary>
    [Test]
    public void OnlyNothing_MeansTheEyeDidntAnswer()
    {
        CallToolResult[] replies =
        [
            Answer("""{"radar":{"detected":false,"metres":0},"heat":{"detected":true}}"""),
            Answer("""{"radar":null,"heat":{"detected":false}}"""),
            Answer("""{"radar":null,"heat":null}"""),
            Error("""{"nagwag/refusal":{"code":"state_refused"}}"""),
            Error("""{"nagwag/refusal":{"code":"state_changed"}}"""),
            Error("""{"nagwag/refusal":{"code":"too_soon"}}"""),
            Error(null),
            Error("""{"nagwag/refusal":{"code":7}}"""),
            new CallToolResult { Content = [new TextContentBlock { Text = "Nobody is there." }] }
        ];

        foreach (var reply in replies) Assert.That(PresenceAnswer.ReadFrom(reply).EyeAnswered, Is.True);
        Assert.That(PresenceAnswer.Nothing.EyeAnswered, Is.False);
    }

    /// <summary>A listening whose Eye was read once, and gives this answer from then on.</summary>
    private static ListeningRig AfterAReading(CallToolResult then) =>
        new(now => now is 0 ? Reply.No : new Reply(PresenceAnswer.ReadFrom(then), TimeSpan.Zero));

    /// <summary>A good answer of the Eye's presence tool that holds this.</summary>
    private static CallToolResult Answer(string told) => new()
    {
        Content = [new TextContentBlock { Text = told }],
        StructuredContent = JsonSerializer.Deserialize<JsonElement>(told)
    };

    /// <summary>An error of that tool with this beside its words, or nothing.</summary>
    private static CallToolResult Error(string? meta) => new()
    {
        IsError = true,
        Content = [new TextContentBlock { Text = "motion_get_presence isn't possible now." }],
        Meta = meta is null ? null : JsonNode.Parse(meta)!.AsObject()
    };
}
