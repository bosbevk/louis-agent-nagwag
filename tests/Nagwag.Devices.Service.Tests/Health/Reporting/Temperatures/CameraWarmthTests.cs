using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Tests.Camera.Cooling;
using Nagwag.Devices.Service.Tests.Clocks;

namespace Nagwag.Devices.Service.Tests.Health.Reporting.Temperatures;

/// <summary>
/// What the health says of an Eye that watches its camera's heat, letter for letter as it travels: both chips with
/// their limits, what the heat lets the camera do, and its last stop. Each page is asked for at 7 seconds past six,
/// after an earlier one on which all was well.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class CameraWarmthTests
{
    private SteppedClock _clock = null!;
    private CameraHeat _heat = null!;
    private WarmthRig _rig = null!;

    /// <summary>The server goes with its test.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>A cool Pi, and a camera that is off.</summary>
    [Test]
    public async Task AllWell_IsWrittenLetterForLetter()
    {
        await StartAsync(new TimeOnly(18, 0, 0));
        GoRound(new TimeOnly(18, 0, 1), piCelsius: 58.532);

        await AssertTheWarmthIsAsync(pi: Number("58.532", "18:00:01"), camera: NoNumber("resting"),
            heat: """
                "stage":"normal","reason":null,"lastStop":null
                """);
    }

    /// <summary>The Pi gets too warm just after a photo.</summary>
    [Test]
    public async Task Slowed_IsWrittenLetterForLetter()
    {
        await StartAsync(new TimeOnly(18, 0, 0));
        TakeAPhoto(new TimeOnly(18, 0, 1), celsius: 44);
        GoRound(new TimeOnly(18, 0, 3), piCelsius: 71.204);

        await AssertTheWarmthIsAsync(pi: Number("71.204", "18:00:03"), camera: Number("44", "18:00:01"),
            heat: """
                "stage":"slowed","reason":"overheated","lastStop":null
                """);
    }

    /// <summary>
    /// The Pi was too hot nineteen minutes ago and hasn't been cool since. The camera is still stopped, though the
    /// number beside it is under the limit for that.
    /// </summary>
    [Test]
    public async Task Stopped_IsWrittenLetterForLetter()
    {
        await StartAsync(new TimeOnly(17, 41, 2));
        GoRound(new TimeOnly(17, 41, 12), piCelsius: 75);
        for (var at = new TimeOnly(17, 41, 18); at <= new TimeOnly(17, 59, 58); at = at.Add(HeatLimits.WatchPeriod))
            GoRound(at, piCelsius: 66.1);

        const string stop = """{"beganAtUtc":"2027-01-10T17:41:12Z","endedAtUtc":null}""";
        await AssertTheWarmthIsAsync(pi: Number("66.1", "17:59:58"), camera: NoNumber("resting"),
            heat: $"""
                "stage":"stopped","reason":"overheated","lastStop":{stop}
                """);
    }

    /// <summary>The Pi's last number got too old, and a photo still came with the camera's own.</summary>
    [Test]
    public async Task ThePiUnreadable_IsWrittenLetterForLetter()
    {
        await StartAsync(new TimeOnly(17, 59, 20));
        for (var at = new TimeOnly(17, 59, 30); at <= new TimeOnly(18, 0, 0); at = at.Add(HeatLimits.WatchPeriod))
            GoRound(at, piCelsius: null);
        TakeAPhoto(new TimeOnly(18, 0, 4), celsius: 43);

        await AssertTheWarmthIsAsync(pi: NoNumber("unreadable"), camera: Number("43", "18:00:04"),
            heat: """
                "stage":"slowed","reason":"heat_unread","lastStop":null
                """);
    }

    /// <summary>
    /// Serves the health of an Eye with the real camera's driver, whose watch has just found a cool Pi and a camera
    /// that is off, and reads it once.
    /// </summary>
    private async Task StartAsync(TimeOnly at)
    {
        _clock = new SteppedClock();
        MoveTo(at);
        _heat = new CameraHeat(HeatLimits.Highest, _clock);
        var journal = new CameraLog(NullLogger<CameraLog>.Instance);
        var driver = new CameraDriver(new PretendCameraHardware(), QuietWatch.BuildOver(_heat), journal, _clock);
        GoRound(at, piCelsius: 40);
        _rig = await WarmthRig.ServedAsync(_clock, driver);

        // Whatever is kept from this page would be told again on the next.
        await _rig.ReadTextAsync();
    }

    /// <summary>One round of the watch at this time: the Pi's chip read, or not, and the camera seen off.</summary>
    private void GoRound(TimeOnly at, double? piCelsius)
    {
        MoveTo(at);
        var read = piCelsius is { } celsius ? new PiTemperature(celsius, _clock.GetTimestamp()) : null;
        _heat.JudgePi(read);
        _heat.TakeLook(_heat.BeginLook(), CameraPowerStatus.Off, holdsAChild: false);
        _heat.HearOfARoundsEnd();
    }

    /// <summary>One photo at this time, with which the camera's chip said that it is this warm.</summary>
    private void TakeAPhoto(TimeOnly at, double celsius)
    {
        MoveTo(at);
        _heat.BeginProgram();
        _heat.JudgeCamera(celsius);
        _heat.EndProgram();
    }

    /// <summary>Moves the clock on to this time of the evening.</summary>
    private void MoveTo(TimeOnly at) =>
        _clock.SetUtcNow(new DateTimeOffset(new DateOnly(2027, 1, 10), at, TimeSpan.Zero));

    /// <summary>A number as it travels, with when it was read.</summary>
    private static string Number(string celsius, string readAt) =>
        $$"""
        "celsius":{"measured":true,"value":{{celsius}}},"readAtUtc":"2027-01-10T{{readAt}}Z","missing":null
        """;

    /// <summary>A number that is missing as it travels, with why.</summary>
    private static string NoNumber(string why) =>
        $$"""
        "celsius":{"measured":false,"value":null},"readAtUtc":null,"missing":"{{why}}"
        """;

    /// <summary>Holds that the health, read at 7 seconds past six, ends with exactly this warmth.</summary>
    private async Task AssertTheWarmthIsAsync(string pi, string camera, string heat)
    {
        MoveTo(new TimeOnly(18, 0, 7));
        const string piLimits = """{"warmFrom":70,"stopFrom":75,"coolUnder":65}""";
        const string cameraLimits = """{"warmFrom":48,"stopFrom":50,"coolUnder":45}""";
        string[] warmth =
        [
            ""","warmth":{"answeredAtUtc":"2027-01-10T18:00:07Z","temperatures":[""",
            $$"""{"of":"pi_chip",{{pi}},"limits":{{piLimits}}},""",
            $$"""{"of":"camera_chip",{{camera}},"limits":{{cameraLimits}}}],"camera":{""",
            heat,
            ""","seesTheCameraOff":true}}}"""
        ];

        Assert.That(await _rig.ReadTextAsync(), Does.EndWith(string.Concat(warmth)));
    }
}
