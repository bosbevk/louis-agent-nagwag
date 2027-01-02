using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;
using Nagwag.Devices.Drivers.IntegrationTests.Bench;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Vitals;

namespace Nagwag.Devices.Drivers.IntegrationTests;

/// <summary>
/// The Pi's vitals are followed on a bench run and nowhere else, and a run whose vitals weren't all kept ends by
/// saying so.
/// </summary>
[Category("Integration")]
public sealed class BenchRunTests
{
    /// <summary>The one mark the pretend board says yes to.</summary>
    private const string MadeUpMark = "not-a-board";

    /// <summary>How long a step that should end may take on a slow machine.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly ConcurrentQueue<MeasurementRow> _rows = [];
    private int _samplersMade;

    /// <summary>No sampler made yet, and nothing written.</summary>
    [SetUp]
    public void StartWithNothing()
    {
        _samplersMade = 0;
        _rows.Clear();
    }

    /// <summary>On an open run one sampler follows the Pi, and what it saw is written by the end.</summary>
    [Test]
    public async Task TheSampler_StartsOnlyOnAnOpenRun()
    {
        var run = RunOver("eye", MadeUpMark, _rows.Enqueue);

        run.Start();
        await AssertItEndsAsync(run.StopAsync(), "the run stops");

        Assert.Multiple(() =>
        {
            Assert.That(_samplersMade, Is.EqualTo(1), "samplers made");
            Assert.That(_rows.Select(row => row.Instrument),
                Is.EqualTo(new[]
                {
                    "MemAvailable", "cpu-thermal", "cpu-thermal readings", "MemAvailable", "vitals ended"
                }));
        });
    }

    /// <summary>
    /// A run whose first reading can't be kept stops there, before any case, since NUnit fails every test under a start
    /// that throws.
    /// </summary>
    [Test]
    public void AFirstReadingThatFails_StopsTheRunAtItsStart()
    {
        var refusal = new IOException("the row is refused");
        var run = RunOver("eye", MadeUpMark, _ => throw refusal);

        Assert.That(run.Start, Throws.Exception.SameAs(refusal));
    }

    /// <summary>
    /// Both of the camera's programs are watched too, a still's and an open camera's, by the names its driver starts
    /// them under.
    /// </summary>
    [Test]
    public void TheWatchedPrograms_HoldBothOfTheCamerasPrograms()
    {
        string runner = Path.GetFileName(Environment.ProcessPath)!;
        string stills = Path.GetFileName(RpicamCameraHardware.Executable);
        string open = Path.GetFileName(RpicamFeedPort.Executable);

        Assert.That(BenchRun.WatchedPrograms,
            Is.EquivalentTo(new[] { runner, BenchRun.ServiceProgram, stills, open }));
    }

    /// <summary>Without the run's word, or on another board, no sampler is made and nothing is written.</summary>
    [TestCase(null, MadeUpMark)]
    [TestCase("eye", "some-other-board")]
    public async Task OnAShutRun_NothingIsMadeOrWritten(string? word, string mark)
    {
        var run = RunOver(word, mark, _rows.Enqueue);

        run.Start();
        await AssertItEndsAsync(run.StopAsync(), "the run stops");

        Assert.Multiple(() =>
        {
            Assert.That(_samplersMade, Is.Zero, "samplers made");
            Assert.That(_rows, Is.Empty);
        });
    }

    /// <summary>
    /// A row that couldn't be kept reaches the run's end, so vitals that stopped early never pass quietly.
    /// </summary>
    [Test]
    public async Task AFailedSampler_IsThrownAtTheRunsEnd()
    {
        var refusal = new IOException("the row is refused");
        var run = RunOver("eye", MadeUpMark, row =>
        {
            if (row.Instrument == "cpu-thermal") throw refusal;
        });

        run.Start();
        var stop = run.StopAsync();
        await AssertItEndsAsync(Task.WhenAny(stop), "the run stops");

        Assert.That(stop.Exception?.InnerException, Is.SameAs(refusal));
    }

    /// <summary>A run started with this word on a board marked like this, whose sampler follows a pretend Pi.</summary>
    private BenchRun RunOver(string? word, string mark, Action<MeasurementRow> append)
    {
        var environment = new Dictionary<string, string?>
        {
            ["NAGWAG_BENCH_RUN"] = word,
            ["Composition__BenchBoard"] = mark
        };
        var gate = new BenchGate(environment.GetValueOrDefault, asked => asked == MadeUpMark);

        return new BenchRun(gate, () =>
        {
            _samplersMade++;
            return new PiVitalsSampler(() => 48312m, ReadMemory, append, new FakeTimeProvider());
        });
    }

    /// <summary>The pretend Pi's memory, one number that never moves.</summary>
    private static IReadOnlyList<PiVitalsReader.Reading> ReadMemory() =>
        [new(VitalsInstrument.MemoryAvailable, "kB", 201344)];

    /// <summary>Waits for work that should end, and fails by its name when it doesn't.</summary>
    private static async Task AssertItEndsAsync(Task work, string what)
    {
        await Task.WhenAny(work, Task.Delay(Patience)).ConfigureAwait(false);

        Assert.That(work.IsCompleted, $"in time, {what}");
        await work.ConfigureAwait(false);
    }
}
