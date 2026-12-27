using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Packs.Watch.Tests.Health;

/// <summary>
/// What an Eye says of its newest event is read whole or not at all, and the page of an older Eye, which has no word on
/// it, isn't read as one where nothing was noticed.
/// </summary>
public sealed class EyeWakingReadTests
{
    /// <summary>A whole health with a newest event in it, for a test to change one thing in.</summary>
    private const string Whole =
        """
        {"state":"detection","readiness":"ready","parts":[],"heldWork":null,"monitoring":[],
        "pretendParts":["speaker"],"picturesInWatching":"off",
        "lastWaking":{"eventId":"3f2b8c1e-5d47-4a90-9e1b-6c0d2f7a8b34","noticedAtUtc":"2026-12-07T21:00:00.5Z",
        "noticedBy":["radar","heat_sensor"],"isDriving":true},
        "warmth":{"answeredAtUtc":"2026-12-07T21:00:01Z","temperatures":[
        {"of":"pi_chip","celsius":{"measured":false,"value":null},"readAtUtc":null,"missing":"unreadable"}]}}
        """;

    /// <summary>The newest event above as a whole, which an older Eye leaves out.</summary>
    private const string Waking =
        """
        ,
        "lastWaking":{"eventId":"3f2b8c1e-5d47-4a90-9e1b-6c0d2f7a8b34","noticedAtUtc":"2026-12-07T21:00:00.5Z",
        "noticedBy":["radar","heat_sensor"],"isDriving":true}
        """;

    /// <summary>The id, the time, both sensors and whether it drives the Eye are read as they were written.</summary>
    [Test]
    public async Task AnEvent_IsReadWhole()
    {
        var read = await ReadAsync(Whole);

        var waking = read.Health?.LastWaking;
        Assert.Multiple(() =>
        {
            Assert.That(read.Failure, Is.Null);
            Assert.That(waking?.EventId.ToString(), Is.EqualTo("3f2b8c1e-5d47-4a90-9e1b-6c0d2f7a8b34"));
            Assert.That(waking?.NoticedAtUtc,
                Is.EqualTo(new DateTimeOffset(2026, 12, 7, 21, 0, 0, 500, TimeSpan.Zero)));
            Assert.That(waking?.NoticedBy, Is.EqualTo(new[] { DevicePart.Radar, DevicePart.HeatSensor }));
            Assert.That(waking?.IsDriving, Is.True);
        });
    }

    /// <summary>
    /// The page of an older Eye says nothing of an event, and one a little newer nothing of whether it drives. Neither
    /// is guessed at.
    /// </summary>
    [TestCase(Waking, TestName = "AnOlderPage_IsUnread(no word on an event)")]
    [TestCase(",\"isDriving\":true", TestName = "AnOlderPage_IsUnread(no word on whether it drives)")]
    public async Task AnOlderPage_IsUnread(string missing) => AssertIsUnread(await ReadWithAsync(missing, ""));

    /// <summary>An event with one thing missing, or one the contract has no word for, leaves the page unread.</summary>
    [TestCase("true", "null", TestName = "UnreadWaking_ANullForWhetherItDrives")]
    [TestCase("true", "\"yes\"", TestName = "UnreadWaking_AWordForWhetherItDrives")]
    [TestCase("\"radar\"", "\"wheels\"", TestName = "UnreadWaking_AnUnknownSensor")]
    [TestCase("\"radar\"", "1", TestName = "UnreadWaking_ASensorByNumber")]
    [TestCase("\"radar\"", "null", TestName = "UnreadWaking_ANullSensor")]
    [TestCase("\"radar\"", "\"thermal_sensor, sonar\"", TestName = "UnreadWaking_TwoSensorsInOne")]
    [TestCase("[\"radar\",\"heat_sensor\"]", "null", TestName = "UnreadWaking_ANullListOfSensors")]
    [TestCase("\"eventId\":\"3f2b8c1e-5d47-4a90-9e1b-6c0d2f7a8b34\",", "", TestName = "UnreadWaking_NoId")]
    [TestCase("3f2b8c1e-5d47-4a90-9e1b-6c0d2f7a8b34", "00000000-0000-0000-0000-000000000000",
        TestName = "UnreadWaking_AnEmptyId")]
    [TestCase("3f2b8c1e-5d47-4a90-9e1b-6c0d2f7a8b34", "the last one", TestName = "UnreadWaking_WordsForAnId")]
    [TestCase("21:00:00.5Z", "21:00:00.5+00:00", TestName = "UnreadWaking_ATimeWithoutItsZ")]
    [TestCase("\"noticedAtUtc\":\"2026-12-07T21:00:00.5Z\",", "", TestName = "UnreadWaking_NoTime")]
    public async Task AnEventWithOneThingWrong_IsUnread(string right, string wrong) =>
        AssertIsUnread(await ReadWithAsync(right, wrong));

    /// <summary>
    /// A page whose words are all the contract's but which can't be true is unread too: an event no presence sensor
    /// noticed, and a name or a sensor that stands there twice.
    /// </summary>
    [TestCase("[\"radar\",\"heat_sensor\"]", "[]", TestName = "UnreadWaking_NoSensor")]
    [TestCase("\"radar\"", "\"speaker\"", TestName = "UnreadWaking_APartThatIsNoPresenceSensor")]
    [TestCase("\"heat_sensor\"", "\"radar\"", TestName = "UnreadWaking_OneSensorTwice")]
    [TestCase("\"isDriving\":true", "\"isDriving\":false,\"isDriving\":true",
        TestName = "UnreadWaking_WhetherItDrivesTwice")]
    [TestCase("\"isDriving\":true", "\"isDriving\":false,\"IsDriving\":true",
        TestName = "UnreadWaking_WhetherItDrivesTwiceInOtherCapitals")]
    [TestCase("\"isDriving\":true}", "\"isDriving\":true},\"lastWaking\":null",
        TestName = "UnreadWaking_AnEventAndThenNone")]
    [TestCase("\"state\":\"detection\"", "\"state\":\"watching\",\"state\":\"detection\"",
        TestName = "UnreadWaking_TheStateTwice")]
    public async Task APageThatCantBeTrue_IsUnread(string right, string wrong) =>
        AssertIsUnread(await ReadWithAsync(right, wrong));

    /// <summary>
    /// A no can be true in every state, in Detection too, where the state turns a moment before the event is opened.
    /// </summary>
    [Test]
    public async Task ANo_IsReadInEveryState([Values] OperatingState state)
    {
        var page = Whole.Replace("\"detection\"", $"\"{state.Wire()}\"").Replace("true", "false");

        var read = await ReadAsync(page);

        Assert.Multiple(() =>
        {
            Assert.That(read.Failure, Is.Null);
            Assert.That(read.Health?.State, Is.EqualTo(state));
            Assert.That(read.Health?.LastWaking?.IsDriving, Is.False);
        });
    }

    /// <summary>A yes beside a state no event drives in can't be true, so only the four others are read.</summary>
    [TestCase(OperatingState.Boot, false)]
    [TestCase(OperatingState.Watching, false)]
    [TestCase(OperatingState.Detection, true)]
    [TestCase(OperatingState.Verification, true)]
    [TestCase(OperatingState.Tracking, true)]
    [TestCase(OperatingState.Interaction, true)]
    [TestCase(OperatingState.Alert, false)]
    [TestCase(OperatingState.Recovery, false)]
    [TestCase(OperatingState.Fault, false)]
    public async Task AYes_IsReadOnlyWhereAnEventDrives(OperatingState state, bool isRead)
    {
        var read = await ReadAsync(Whole.Replace("\"detection\"", $"\"{state.Wire()}\""));

        Assert.Multiple(() =>
        {
            Assert.That(read.Health?.LastWaking?.IsDriving, Is.EqualTo(isRead ? true : null));
            Assert.That(read.Failure, Is.EqualTo(isRead ? null : "JsonException"));
        });
    }

    /// <summary>What the page is read as with this one thing in it changed.</summary>
    private static Task<HealthRead> ReadWithAsync(string right, string wrong)
    {
        // A raw string's line ends are the file's own, and so are the page's.
        var page = Whole.Replace(right, wrong);
        Assert.That(page, Is.Not.EqualTo(Whole), "the case changes something");
        return ReadAsync(page);
    }

    /// <summary>What this answer of an Eye's is read as.</summary>
    private static Task<HealthRead> ReadAsync(string answer) => EyeHealthReader.ReadAsync(Task.FromResult(answer));

    /// <summary>Holds that nothing of the answer was kept, since it wasn't a health in the contract's words.</summary>
    private static void AssertIsUnread(HealthRead read) =>
        Assert.Multiple(() =>
        {
            Assert.That(read.Health, Is.Null);
            Assert.That(read.Failure, Is.EqualTo("JsonException"));
        });
}
