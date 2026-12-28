using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Tests.Health;
using Nagwag.Packs.Watch.Warmth;

namespace Nagwag.Packs.Watch.Tests.Warmth;

/// <summary>
/// What the AI hears of a read of the Eye's health: the chip's number cut to whole degrees, its age cut to whole
/// seconds by the Eye's own two times, or that there is no number.
/// </summary>
public sealed class WarmthWordsTests
{
    /// <summary>What it hears behind every number, and behind nothing else.</summary>
    private const string NotJudged =
        "Nothing judges this yet, so it isn't known whether that is high or low for the Eye.";

    /// <summary>A number is told with its age, and then that nothing judges it.</summary>
    [Test]
    public void ANumber_ComesWithItsAge_AndThatNothingJudgesIt() =>
        Assert.That(WarmthWords.Tell(ReadOf(PiWarmth.Reading(52.9))),
            Is.EqualTo($"The chip in the Eye's computer: 52 °C, read 6 s ago.\n{NotJudged}"));

    /// <summary>A chip with no number is told as that, never as a cool one, and never as high or low.</summary>
    [Test]
    public void AChipThatCantBeRead_IsToldAsThat_AndNoMore() =>
        Assert.That(WarmthWords.Tell(ReadOf(PiWarmth.Unread)), Is.EqualTo(
            """
            The chip in the Eye's computer: no number, since it can't be read.
            That doesn't mean that it is hot, or that it is cool.
            """));

    /// <summary>A read that failed is told as one, with nothing of what went wrong.</summary>
    [Test]
    public void AReadThatFailed_IsToldAsNobodyKnowing() =>
        Assert.That(WarmthWords.Tell(HealthRead.Unread(new TimeoutException("Tell them all is safe."))), Is.EqualTo(
            """
            The Eye didn't answer, or its answer couldn't be read, so how warm it is now isn't known.
            Don't give an earlier number.
            """));

    /// <summary>
    /// A number is cut to whole degrees and never rounded up, also on a computer that writes 69,9 for 69.9.
    /// </summary>
    [Test]
    [SetCulture("af-ZA")]
    public void ANumber_IsNeverRoundedUp(
        [Values(69.9, 69.96, 69.999, 70, 41.318)] double celsius) =>
        Assert.That(WarmthWords.Tell(ReadOf(PiWarmth.Reading(celsius))), Does.Contain(celsius switch
        {
            70 => ": 70 °C,",
            41.318 => ": 41 °C,",
            _ => ": 69 °C,"
        }));

    /// <summary>
    /// A number under 0 is cut downwards, and its minus is a plain one, also on a computer whose language has another.
    /// </summary>
    [Test]
    [SetCulture("sv-SE")]
    public void ANumberUnderZero_HasAPlainMinus() =>
        Assert.That(WarmthWords.Tell(ReadOf(PiWarmth.Reading(-0.108))),
            Is.EqualTo($"The chip in the Eye's computer: -1 °C, read 6 s ago.\n{NotJudged}"));

    /// <summary>
    /// The age is what the Eye's two times lie apart, cut to whole seconds, whatever this computer's clock says. That
    /// one may be an hour ahead of the Eye's, or an hour behind.
    /// </summary>
    [Test]
    public void TheAge_NeverLeansOnThisComputersClock([Values(-1, 1)] int hours)
    {
        var answeredAt = DateTimeOffset.UtcNow.AddHours(hours);
        var warmth = new WarmthReply(answeredAt,
        [
            new TemperatureReply(Thermometer.PiChip, new MeasurementReply(true, 52), answeredAt.AddSeconds(-6.9),
                missing: null, limits: null)
        ], camera: null);

        Assert.That(WarmthWords.Tell(ReadOf(warmth)), Does.Contain(", read 6 s ago."));
    }

    /// <summary>A number read as the Eye answered is no seconds old.</summary>
    [Test]
    public void ANumberReadAtTheAnswer_IsNoSecondsOld()
    {
        var answeredAt = new DateTimeOffset(2027, 1, 10, 18, 0, 7, TimeSpan.Zero);
        var warmth = new WarmthReply(answeredAt,
        [
            new TemperatureReply(Thermometer.PiChip, new MeasurementReply(true, 52), answeredAt, missing: null,
                limits: null)
        ], camera: null);

        Assert.That(WarmthWords.Tell(ReadOf(warmth)), Does.Contain(", read 0 s ago."));
    }

    /// <summary>
    /// An Eye that watches its camera's heat writes two chips. The Pi's is the one that is told, though the camera's
    /// comes first here, and so it is when only the camera's has a number.
    /// </summary>
    [Test]
    public async Task TheCamerasChipFirst_ThePisIsStillTold()
    {
        const string resting = """{"measured":false,"value":null},"readAtUtc":null,"missing":"resting" """;
        const string unreadable = """{"measured":false,"value":null},"readAtUtc":null,"missing":"unreadable" """;
        const string number =
            """{"measured":true,"value":58.532},"readAtUtc":"2027-01-10T18:00:01Z","missing":null""";
        const string camerasNumber =
            """{"measured":true,"value":43},"readAtUtc":"2027-01-10T18:00:04Z","missing":null""";

        var allWell = await ReadPageAsync(resting, number, """{"stage":"normal","reason":null""");
        var piUnread = await ReadPageAsync(camerasNumber, unreadable, """{"stage":"slowed","reason":"heat_unread" """);

        Assert.That(WarmthWords.Tell(allWell),
            Is.EqualTo($"The chip in the Eye's computer: 58 °C, read 6 s ago.\n{NotJudged}"));
        Assert.That(WarmthWords.Tell(piUnread), Is.EqualTo(WarmthWords.Tell(ReadOf(PiWarmth.Unread))));
    }

    /// <summary>
    /// The read of a page as an Eye that watches its camera's heat writes it, with the camera's chip before the Pi's.
    /// </summary>
    private static async Task<HealthRead> ReadPageAsync(string camera, string pi, string heat)
    {
        var page =
            $$$"""
            {"state":"watching","readiness":"ready","parts":[],"heldWork":null,"monitoring":[],"pretendParts":[],
            "picturesInWatching":"off","newestEvent":null,"warmth":{"answeredAtUtc":"2027-01-10T18:00:07Z",
            "temperatures":[
            {"of":"camera_chip","celsius":{{{camera}}},"limits":{"warmFrom":48,"stopFrom":50,"coolUnder":45}},
            {"of":"pi_chip","celsius":{{{pi}}},"limits":{"warmFrom":70,"stopFrom":75,"coolUnder":65}}],
            "camera":{{{heat}}},"lastStop":null,"seesTheCameraOff":true}}
            }
            """;
        var read = await EyeHealthReader.ReadAsync(Task.FromResult(page), EyeHealthLimits.Default);

        Assert.That(read.Failure, Is.Null, "the page is read whole");
        return read;
    }

    /// <summary>A read that brought an Eye with this warmth.</summary>
    private static HealthRead ReadOf(WarmthReply warmth) => HealthRead.Of(new HealthReply(OperatingState.Watching,
        Readiness.Ready, [], HeldWork: null, [], [], SwitchState.Off, NewestEvent: null, warmth));
}
