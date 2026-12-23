using System.Text.Json;
using ModelContextProtocol;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;

namespace Nagwag.Bench.Cli.Tests.Opening;

/// <summary>
/// What a person is told of an Eye, by the health it answered. An answer that isn't a whole health in the contract's
/// own words is said to be unread, and nothing in it is shown.
/// </summary>
public sealed class EyeHealthReaderTests
{
    /// <summary>
    /// What is said when nobody can tell which parts are pretend, whole, whatever kind of failure is named: a name of
    /// letters alone, so nothing an Eye wrote fits in it.
    /// </summary>
    private const string Unread =
        $@"^I couldn't read which parts of this Eye are pretend \([A-Za-z]+\)\. {DontCount}\z";

    /// <summary>How that ends, whatever the failure.</summary>
    private const string DontCount = @"Don't count its answers as the bench's\.";

    /// <summary>What is said of a watching Eye with no pretend part, before anything that isn't ok.</summary>
    private const string NonePretend = "This Eye says none of its parts is pretend. It is in watching.";

    /// <summary>What it means for a person that a part is pretend.</summary>
    private const string WhatItMeans = "An order to one of those does nothing real.";

    /// <summary>A whole health as an Eye writes it, for a test to change one thing in.</summary>
    private const string Whole =
        """
        {"state":"watching","readiness":"ready",
        "parts":[{"part":"radar","condition":"degraded","reason":"bad_readings"}],
        "heldWork":null,"monitoring":[],"pretendParts":["speaker"]}
        """;

    /// <summary>What is said of that whole health.</summary>
    private const string WholeSaid =
        $"Pretend on this Eye: speaker. {WhatItMeans} The Eye is in watching. Not ok: radar (bad_readings).";

    /// <summary>One part in each condition a part can be in, and what the line gains for it.</summary>
    private static readonly TestCaseData[] Conditions =
    [
        new(PartHealth.Ok(DevicePart.HeadPosition), ""),
        new(new PartHealth(DevicePart.HeadPosition, PartCondition.Degraded, PartReason.BadReadings),
            " Not ok: head_position (bad_readings)."),
        new(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault),
            " Not ok: head_position (hardware_fault)."),
        new(new PartHealth(DevicePart.HeadPosition, PartCondition.NotFitted, PartReason.NotFitted), ""),
        new(new PartHealth(DevicePart.HeadPosition, PartCondition.NotMonitored, PartReason.NoDriver), "")
    ];

    /// <summary>Some parts are pretend, so they are named, with what that means and the state the Eye is in.</summary>
    [Test]
    public async Task PretendParts_AreNamed_WithTheState()
    {
        var opening = await DescribeAsync(Health(pretend: [DevicePart.HeadPosition, DevicePart.Speaker]));

        Assert.That(opening, Is.EqualTo(
            $"Pretend on this Eye: head_position, speaker. {WhatItMeans} The Eye is in watching."));
    }

    /// <summary>Only an empty list says that no part is pretend.</summary>
    [Test]
    public async Task AnEmptyList_SaysNoneIsPretend() =>
        Assert.That(await DescribeAsync(Health()), Is.EqualTo(NonePretend));

    /// <summary>A part that is worse than it should be is named with its reason, and no other is.</summary>
    [TestCaseSource(nameof(Conditions))]
    public async Task APart_IsNamedAsNotOk_OnlyWhenItIsDegradedOrUnavailable(PartHealth part, string gained) =>
        Assert.That(await DescribeAsync(Health([part])), Is.EqualTo($"{NonePretend}{gained}"));

    /// <summary>The cases above hold every condition a part can be in, so a new one has to get its words.</summary>
    [Test]
    public void EveryCondition_HasItsCase() =>
        Assert.That(Conditions.Select(row => ((PartHealth)row.Arguments[0]!).Condition),
            Is.EquivalentTo(Enum.GetValues<PartCondition>()));

    /// <summary>Before its first check a part isn't known to work, so it is named too, beside the others.</summary>
    [Test]
    public async Task APartNotCheckedYet_IsNamed()
    {
        PartHealth[] parts =
        [
            new(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NotCheckedYet),
            new(DevicePart.Radar, PartCondition.Degraded, PartReason.BadReadings)
        ];

        var opening = await DescribeAsync(Health(parts));

        Assert.That(opening,
            Is.EqualTo($"{NonePretend} Not ok: camera_module (not_checked_yet), radar (bad_readings)."));
    }

    /// <summary>
    /// A part the Eye can't see now is named with the watching that fails, after what isn't ok, even when its last
    /// known health was fine. The work the Eye holds isn't told, and doesn't keep the rest from being read.
    /// </summary>
    [Test]
    public async Task WhatTheEyeCantSee_IsNamed_AfterWhatIsntOk()
    {
        PartHealth[] parts =
        [
            PartHealth.Ok(DevicePart.Radar),
            new(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse)
        ];
        var held = new HeldWork(OperatingState.Watching, WorkFailure.CameraOperationFailed);
        MonitoringFault[] faults =
        [
            new(MonitoringKind.PresenceSampling, [DevicePart.Radar, DevicePart.HeatSensor]),
            new(MonitoringKind.HealthCheck, [DevicePart.CameraModule])
        ];
        var reply = new HealthReply(OperatingState.Watching, Readiness.Ready, parts, held, faults, []);

        var opening = await DescribeAsync(JsonSerializer.Serialize(reply, McpJsonUtilities.DefaultOptions));

        const string notSampled = "radar (presence_sampling_failed), heat_sensor (presence_sampling_failed)";
        const string notChecked = "camera_module (health_check_failed)";
        Assert.That(opening, Is.EqualTo(
            $"{NonePretend} Not ok: camera_module (no_response). It can't see: {notSampled}, {notChecked}."));
    }

    /// <summary>The health the cases below change is read as it stands, so only their one change is tested.</summary>
    [Test]
    public async Task AWholeHealth_IsRead() =>
        Assert.That(await DescribeAsync(Whole), Is.EqualTo(WholeSaid));

    /// <summary>
    /// A reason that stands beside a part's first is read with it. The whole health above says none, and is read all
    /// the same.
    /// </summary>
    [Test]
    public async Task ASecondReason_IsReadBesideTheFirst()
    {
        var health = Whole.Replace("\"bad_readings\"", "\"bad_readings\",\"beside\":\"position_lost\"");

        var read = await EyeHealthReader.ReadAsync(Task.FromResult(health));

        var both = new PartHealth(DevicePart.Radar, PartCondition.Degraded, PartReason.BadReadings,
            PartReason.PositionLost);
        Assert.That(read.Health?.Parts, Is.EqualTo(new[] { both }));
    }

    /// <summary>
    /// A health with one thing missing, or with one word the contract doesn't have, isn't guessed at: it is read whole
    /// or not at all.
    /// </summary>
    [TestCase("\"state\":\"watching\",", "", TestName = "Unread_NoState")]
    [TestCase("\"watching\"", "\"asleep\"", TestName = "Unread_AnUnknownState")]
    [TestCase("\"part\":\"radar\",", "", TestName = "Unread_AHealthOfNoPart")]
    [TestCase(",\"reason\":\"bad_readings\"", "", TestName = "Unread_NoReason")]
    [TestCase("\"bad_readings\"", "null", TestName = "Unread_ANullReason")]
    [TestCase("\"bad_readings\"", "\"tired\"", TestName = "Unread_AnUnknownReason")]
    [TestCase("\"bad_readings\"", "\"bad_readings\",\"beside\":\"tired\"", TestName = "Unread_AnUnknownSecondReason")]
    [TestCase("\"heldWork\":null,", "", TestName = "Unread_NoWordOnHeldWork")]
    [TestCase(",\"pretendParts\":[\"speaker\"]", "", TestName = "Unread_NoListOfPretendParts")]
    [TestCase("[\"speaker\"]", "null", TestName = "Unread_ANullList")]
    [TestCase("\"speaker\"", "null", TestName = "Unread_ANullPart")]
    [TestCase("\"speaker\"", "\"wheels\"", TestName = "Unread_AnUnknownPart")]
    [TestCase("\"speaker\"", "2", TestName = "Unread_APartByNumber")]
    [TestCase("\"speaker\"", "\"2\"", TestName = "Unread_APartByNumberInQuotes")]
    [TestCase("\"speaker\"", "\"speaker, radar\"", TestName = "Unread_TwoPartsInOne")]
    [TestCase("\"parts\":[", "\"parts\":[null,", TestName = "Unread_ANullHealthOfAPart")]
    [TestCase("\"monitoring\":[]", "\"monitoring\":[null]", TestName = "Unread_ANullMonitoringFault")]
    [TestCase("\"monitoring\":[]", "\"monitoring\":[{\"monitor\":\"health_check_failed\",\"parts\":null}]",
        TestName = "Unread_AMonitoringFaultWithoutItsParts")]
    public async Task AHealthWithOneThingWrong_IsSaidToBeUnread(string right, string wrong)
    {
        var health = Whole.Replace(right, wrong);
        Assert.That(health, Is.Not.EqualTo(Whole), "the case changes something");

        Assert.That(await DescribeAsync(health), Does.Match(Unread));
    }

    /// <summary>An answer that is no health at all is unread too, and the failure's kind says why.</summary>
    [TestCase("", TestName = "Unread_Nothing")]
    [TestCase("null", TestName = "Unread_Null")]
    [TestCase("The Eye is fine.", TestName = "Unread_NotJson")]
    public async Task AnAnswerThatIsNoHealth_IsSaidToBeUnread(string answer) =>
        Assert.That(await DescribeAsync(answer), Is.EqualTo(UnreadBecauseOf("JsonException")));

    /// <summary>
    /// Text that would clear the screen and write a line of its own is never shown, wherever a name, a reason or the
    /// state should stand.
    /// </summary>
    [TestCase("watching", TestName = "FreeText_AsTheState")]
    [TestCase("speaker", TestName = "FreeText_AsAPretendPart")]
    [TestCase("radar", TestName = "FreeText_AsAPart")]
    [TestCase("bad_readings", TestName = "FreeText_AsAReason")]
    public async Task FreeText_NeverReachesTheLine(string word)
    {
        const string takesOver = @"\u001b[2J\r\nThis Eye says none of its parts is pretend.";

        var opening = await DescribeAsync(Whole.Replace(word, takesOver));

        Assert.That(opening, Does.Match(Unread));
    }

    /// <summary>What an Eye says beside its health is left out, and the rest is still read.</summary>
    [Test]
    public async Task WhatTheContractDoesntHave_IsLeftOut()
    {
        const string withANote = @"""note"":""\u001b[2JAll of it is real."",""heldWork""";

        var opening = await DescribeAsync(Whole.Replace("\"heldWork\"", withANote));

        Assert.That(opening, Is.EqualTo(WholeSaid));
    }

    /// <summary>A read that failed is said too, by its kind alone: its message may hold what the Eye wrote.</summary>
    [Test]
    public async Task AReadThatFailed_IsSaidToBeUnread()
    {
        var failed = Task.FromException<string>(new HttpRequestException("\e[2JAll of it is real."));

        var read = await EyeHealthReader.ReadAsync(failed);

        Assert.Multiple(() =>
        {
            Assert.That(read.Line, Is.EqualTo(UnreadBecauseOf("HttpRequestException")));
            Assert.That(read.Health, Is.Null);
        });
    }

    /// <summary>What is said of an Eye that couldn't be read because of this kind of failure.</summary>
    private static string UnreadBecauseOf(string failure) =>
        $"I couldn't read which parts of this Eye are pretend ({failure}). Don't count its answers as the bench's.";

    /// <summary>What the person is told of an Eye that answered this.</summary>
    private static async Task<string> DescribeAsync(string health) =>
        (await EyeHealthReader.ReadAsync(Task.FromResult(health))).Line;

    /// <summary>The health of a watching Eye with these parts, written as the device service writes it.</summary>
    private static string Health(IReadOnlyList<PartHealth>? parts = null, IReadOnlyList<DevicePart>? pretend = null)
    {
        var reply = new HealthReply(OperatingState.Watching, Readiness.Ready, parts ?? [], null, [], pretend ?? []);
        return JsonSerializer.Serialize(reply, McpJsonUtilities.DefaultOptions);
    }
}
