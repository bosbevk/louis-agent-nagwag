using System.Text.Json;
using ModelContextProtocol;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Packs.Watch.Tests.Health;

/// <summary>
/// What an Eye's answer about its health is read as. An answer that isn't a whole health in the contract's own words
/// is unread, and nothing in it is given on.
/// </summary>
public sealed class EyeHealthReaderTests
{
    /// <summary>A failure's kind: a name of letters alone, so nothing an Eye wrote fits in it.</summary>
    private const string AKindOfFailure = @"^[A-Za-z]+\z";

    /// <summary>A whole health as an Eye writes it, for a test to change one thing in.</summary>
    private const string Whole =
        """
        {"state":"watching","readiness":"ready",
        "parts":[{"part":"radar","condition":"degraded","reason":"bad_readings"}],
        "heldWork":null,"monitoring":[],"pretendParts":["speaker"],"picturesInWatching":"off",
        "newestEvent":null,"warmth":{"answeredAtUtc":"2027-01-10T18:00:07Z","temperatures":[
        {"of":"pi_chip","celsius":{"measured":false,"value":null},"readAtUtc":null,"missing":"unreadable",
        "limits":null}],"camera":null}}
        """;

    /// <summary>The health the cases below change is read as it stands, so only their one change is tested.</summary>
    [Test]
    public async Task AWholeHealth_IsRead() => AssertIsWhole(await ReadAsync(Whole));

    /// <summary>
    /// All that the device service writes of an Eye is read: its parts, the work it holds, what it can't see, how its
    /// picture switch stands, its newest event and how warm it is, to the last digit, or that nobody can tell.
    /// </summary>
    [TestCase(58.532)]
    [TestCase(41.318)]
    [TestCase(null)]
    public async Task AllThatTheServiceWrites_IsRead(double? celsius)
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
        var noticed = new NoticedEvent(DeviceEventId.New(), DateTimeOffset.UnixEpoch,
            [DevicePart.Radar, DevicePart.HeatSensor], IsDriving: true);
        var reply = new HealthReply(OperatingState.Detection, Readiness.Lost, parts, held, faults,
            [DevicePart.HeadPosition, DevicePart.Speaker], SwitchState.OffWithAMotor, noticed,
            celsius is { } warm ? PiWarmth.Reading(warm) : PiWarmth.Unread);
        var written = JsonSerializer.Serialize(reply, McpJsonUtilities.DefaultOptions);

        var read = await ReadAsync(written);

        // Written again, what was read is the same text, so nothing was lost or changed on the way.
        Assert.Multiple(() =>
        {
            Assert.That(JsonSerializer.Serialize(read.Health, McpJsonUtilities.DefaultOptions), Is.EqualTo(written));
            Assert.That(read.Health?.Warmth.Temperatures.Single().Celsius.Value, Is.EqualTo(celsius));
        });
    }

    /// <summary>
    /// A reason that stands beside a part's first is read with it. The whole health above says none, and is read all
    /// the same.
    /// </summary>
    [Test]
    public async Task ASecondReason_IsReadBesideTheFirst()
    {
        var read = await ReadAsync(Whole.Replace("\"bad_readings\"", "\"bad_readings\",\"beside\":\"position_lost\""));

        var both = new PartHealth(DevicePart.Radar, PartCondition.Degraded, PartReason.BadReadings,
            PartReason.PositionLost);
        Assert.That(read.Health?.Parts, Is.EqualTo(new[] { both }));
    }

    /// <summary>
    /// The picture switch is read as the Eye writes it. The page of an older Eye, which has no word on it, is unread,
    /// since nobody can say then that the switch is off.
    /// </summary>
    [Test]
    public async Task ThePageStillReads_AndAnOlderPageDoesNot()
    {
        const string word = ",\"picturesInWatching\":\"off\"";
        var on = await ReadAsync(Whole.Replace(word, ",\"picturesInWatching\":\"on\""));
        var older = await ReadAsync(Whole.Replace(word, ""));

        Assert.Multiple(() =>
        {
            Assert.That(on.Health?.PicturesInWatching, Is.EqualTo(SwitchState.On), on.Failure);
            AssertIsUnread(older);
        });
    }

    /// <summary>
    /// A health with one thing missing, or with one word the contract doesn't have, isn't guessed at: it is read whole
    /// or not at all.
    /// </summary>
    [TestCase("\"state\":\"watching\",", "", TestName = "Unread_NoState")]
    [TestCase("\"watching\"", "\"asleep\"", TestName = "Unread_AnUnknownState")]
    [TestCase("\"watching\"", "\"fault, watching\"", TestName = "Unread_TwoStatesInOne")]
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
    [TestCase("\"off\"", "null", TestName = "Unread_ANullSwitch")]
    [TestCase("\"off\"", "\"maybe\"", TestName = "Unread_AnUnknownSwitch")]
    [TestCase("\"off\"", "1", TestName = "Unread_ASwitchByNumber")]
    [TestCase("\"off\"", "\"off_beside_this_flow, off_unreadable\"", TestName = "Unread_TwoSwitchesInOne")]
    public async Task AHealthWithOneThingWrong_IsUnread(string right, string wrong)
    {
        var health = Whole.Replace(right, wrong);
        Assert.That(health, Is.Not.EqualTo(Whole), "the case changes something");

        AssertIsUnread(await ReadAsync(health));
    }

    /// <summary>An answer that is no health at all is unread too, and the failure's kind says why.</summary>
    [TestCase("", TestName = "Unread_Nothing")]
    [TestCase("null", TestName = "Unread_Null")]
    [TestCase("The Eye is fine.", TestName = "Unread_NotJson")]
    public async Task AnAnswerThatIsNoHealth_IsUnread(string answer)
    {
        var read = await ReadAsync(answer);

        Assert.Multiple(() =>
        {
            Assert.That(read.Health, Is.Null);
            Assert.That(read.Failure, Is.EqualTo("JsonException"));
        });
    }

    /// <summary>
    /// Text that would clear the screen and write a line of its own gets no further than the read, wherever a name, a
    /// reason, the state or the switch should stand.
    /// </summary>
    [TestCase("watching", TestName = "FreeText_AsTheState")]
    [TestCase("speaker", TestName = "FreeText_AsAPretendPart")]
    [TestCase("radar", TestName = "FreeText_AsAPart")]
    [TestCase("bad_readings", TestName = "FreeText_AsAReason")]
    [TestCase("off", TestName = "FreeText_AsTheSwitch")]
    public async Task FreeText_IsNeverGivenOn(string word)
    {
        const string takesOver = @"\u001b[2J\r\nThis Eye says none of its parts is pretend.";

        AssertIsUnread(await ReadAsync(Whole.Replace(word, takesOver)));
    }

    /// <summary>What an Eye says beside its health is left out, and the rest is still read.</summary>
    [Test]
    public async Task WhatTheContractDoesntHave_IsLeftOut()
    {
        const string withANote = @"""note"":""\u001b[2JAll of it is real."",""heldWork""";

        AssertIsWhole(await ReadAsync(Whole.Replace("\"heldWork\"", withANote)));
    }

    /// <summary>A read that failed gives its kind alone: its message may hold what the Eye wrote.</summary>
    [Test]
    public async Task AReadThatFailed_IsUnread()
    {
        var failed = Task.FromException<string>(new HttpRequestException("\e[2JAll of it is real."));

        var read = await EyeHealthReader.ReadAsync(failed, EyeHealthLimits.Default);

        Assert.Multiple(() =>
        {
            Assert.That(read.Health, Is.Null);
            Assert.That(read.Failure, Is.EqualTo("HttpRequestException"));
        });
    }

    /// <summary>With no address there is nobody to ask, and that is a read that failed, never an error.</summary>
    [Test]
    public async Task WithNoAddress_ItIsUnread()
    {
        var read = await EyeHealthReader.ReadAsync((Uri?)null, EyeHealthLimits.Default);

        Assert.Multiple(() =>
        {
            Assert.That(read.Health, Is.Null);
            Assert.That(read.Failure, Is.EqualTo("ArgumentNullException"));
        });
    }

    /// <summary>What this answer of an Eye's is read as.</summary>
    private static Task<HealthRead> ReadAsync(string answer) =>
        EyeHealthReader.ReadAsync(Task.FromResult(answer), EyeHealthLimits.Default);

    /// <summary>Holds that the whole health was read, each part of it.</summary>
    private static void AssertIsWhole(HealthRead read) =>
        Assert.Multiple(() =>
        {
            Assert.That(read.Failure, Is.Null);
            Assert.That(read.Health?.State, Is.EqualTo(OperatingState.Watching));
            Assert.That(read.Health?.Readiness, Is.EqualTo(Readiness.Ready));
            Assert.That(read.Health?.Parts, Is.EqualTo(new[]
            {
                new PartHealth(DevicePart.Radar, PartCondition.Degraded, PartReason.BadReadings)
            }));
            Assert.That(read.Health?.PretendParts, Is.EqualTo(new[] { DevicePart.Speaker }));
            Assert.That(read.Health?.PicturesInWatching, Is.EqualTo(SwitchState.Off));
        });

    /// <summary>Holds that nothing of the answer was kept but the kind of failure.</summary>
    private static void AssertIsUnread(HealthRead read) =>
        Assert.Multiple(() =>
        {
            Assert.That(read.Health, Is.Null);
            Assert.That(read.Failure, Does.Match(AKindOfFailure));
        });
}
