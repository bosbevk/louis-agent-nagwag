using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Warming;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Contract.State;
using Nagwag.Spotter.RfDetr.Tests.Timing;

namespace Nagwag.Spotter.RfDetr.Tests.Warming;

/// <summary>What a person gets for typing "warming", over a pretend Eye and a clock that skips each pause.</summary>
public sealed class WarmingRunTests
{
    private const string Counted = "The heat sensor counted a new movement, number";

    /// <summary>Half an hour is a row every 10 seconds, and a cool Eye with every number there passes.</summary>
    [Test]
    public async Task ACoolEye_Passes_WithARowEveryTenSeconds()
    {
        var (verdict, said) = await RunAsync(30, _ => 36, _ => Printed());

        Assert.That(verdict, Is.EqualTo(EvalVerdict.Passed));
        // The first row has nothing before it to tell the processor's work by.
        Assert.That(said.Split("camera 36 C, Pi 41.5 C, busy 25%, free 120+80 MB, 0x0, moved 0"),
            Has.Length.EqualTo(181));
    }

    /// <summary>The test ends at the row that is too warm, and after three in a row with no warmth.</summary>
    [TestCase(47, 48, EvalVerdict.Missed, "got too warm")]
    [TestCase(null, null, EvalVerdict.Unfinished, "three times in a row")]
    public async Task TooWarmOrUnread_EndsIt(int? first, int? third, EvalVerdict verdict, string why)
    {
        var rows = 0;
        var came = await RunAsync(30, row => (rows = row + 1) < 3 ? first : third, _ => Printed());

        Assert.That((came.Verdict, rows), Is.EqualTo((verdict, 3)));
        Assert.That(came.Said, Does.Contain(why));
    }

    /// <summary>One number missing is no pass, and a Pi that slowed itself is a miss.</summary>
    [TestCase("", EvalVerdict.Unfinished)]
    [TestCase("0x50000", EvalVerdict.Missed)]
    public async Task ARowThatIsNotWell_IsNoPass(string throttled, EvalVerdict verdict)
    {
        var notWell = throttled.Length == 0 ? "" : Printed(throttled);
        var came = await RunAsync(1, _ => 36, row => row == 2 ? notWell : Printed());

        Assert.That(came.Verdict, Is.EqualTo(verdict));
    }

    /// <summary>Each movement in the Eye's log is written once, and one from before the test never.</summary>
    [Test]
    public async Task EachMovementCounted_IsToldOnce()
    {
        string[] log = [$"08:00 {Counted} 1 since", $"08:01 {Counted} 2 since", $"08:02 {Counted} 3 since"];

        var (_, said) = await RunAsync(1, _ => 36, row => Printed(log: log[..Math.Min(row + 1, 3)]));

        Assert.That(said.Split('\n').Where(line => line.Contains(Counted)).Select(line => line[..5]),
            Is.EqualTo(new[] { "08:01", "08:02" }));
        Assert.That(said, Does.Contain("Movements counted: 2."));
    }

    /// <summary>The first movement after a log that told of none is one, whatever its number.</summary>
    [Test]
    public async Task AFirstMovementLate_IsOne()
    {
        var (_, said) = await RunAsync(1, _ => 36,
            row => row < 3 ? Printed() : Printed(log: $"08:03 {Counted} 37 since"));

        Assert.That(said, Does.Contain("Movements counted: 1."));
    }

    /// <summary>A log's name goes into a line of the Pi's shell, so only a plain name is taken.</summary>
    [TestCase("", 30)]
    [TestCase("45 eye-logs/run.log", 45)]
    [TestCase("30 logs/;reboot", null)]
    [TestCase("0", null)]
    [TestCase("30 a;reboot", null)]
    [TestCase("30 -n", null)]
    public void OnlyMinutesAndAPlainName_AreTaken(string words, int? minutes) =>
        Assert.That(AskedWarming.From(words.Split(' ', StringSplitOptions.RemoveEmptyEntries))?.Minutes,
            Is.EqualTo(minutes));

    /// <summary>Runs it over a camera and a Pi that say this at each row, counted from 0.</summary>
    private static async Task<(EvalVerdict Verdict, string Said)> RunAsync(int minutes, Func<int, int?> camera,
        Func<int, string> printed)
    {
        var (health, pi) = (0, 0);
        using var screen = new StringWriter();
        var run = new WarmingRun(screen, () => Task.FromResult<HealthReply?>(Health(camera(health++))),
            _ => Task.FromResult(CountNext()), new SkippingClock());
        var verdict = await run.RunAsync(minutes, CancellationToken.None);
        return (verdict, screen.ToString());

        PiCounts? CountNext()
        {
            var now = printed(pi++);
            return PiCounts.From(now.Replace("BUSY", $"{pi * 100}").Replace("REST", $"{pi * 300}"));
        }
    }

    /// <summary>What a Pi with one core in four busy prints.</summary>
    private static string Printed(string throttled = "0x0", params string[] log) => $"""
        cpu  BUSY 0 0 REST 0 0 0 0
        cpu0 1 2 3 4 5 6 7 8
        MemAvailable:     122880 kB
        CmaFree:           81920 kB
        throttled={throttled}
        log=there
        {string.Join('\n', log)}
        """;

    private static HealthReply Health(int? camera)
    {
        var limits = new LimitsReply(48, 50, 45);
        var warmth = new WarmthReply(DateTimeOffset.UnixEpoch,
            [Read(Thermometer.PiChip, 41.5, limits), Read(Thermometer.CameraChip, camera, limits)],
            new CameraHeatReply(WarmthStage.Normal, null, null, SeesTheCameraOff: true));
        return new HealthReply(OperatingState.Watching, Readiness.Ready, [], null, [], [], SwitchState.Off, null,
            warmth);
    }

    private static TemperatureReply Read(Thermometer of, double? celsius, LimitsReply limits) =>
        new(of, new MeasurementReply(celsius.HasValue, celsius), celsius.HasValue ? DateTimeOffset.UnixEpoch : null,
            celsius.HasValue ? null : MissingTemperature.Resting, limits);
}
