using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;
using Nagwag.Devices.Drivers.IntegrationTests.Bench;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Vitals;

namespace Nagwag.Devices.Drivers.IntegrationTests;

/// <summary>
/// Follows the Pi's own heat and memory from before the first test of a bench run until after the last. Anywhere else
/// it does nothing.
/// </summary>
[SetUpFixture]
public sealed class BenchRun
{
    /// <summary>The device service's program, which a run may have beside it.</summary>
    internal const string ServiceProgram = "Nagwag.Devices.Service";

    /// <summary>
    /// The programs whose memory a run writes down: this one, the service it may have beside it, and the camera's two,
    /// for a still and for a camera that is kept open.
    /// </summary>
    internal static IReadOnlyList<string> WatchedPrograms { get; } =
    [
        Path.GetFileName(Environment.ProcessPath)!,
        ServiceProgram,
        Path.GetFileName(RpicamCameraHardware.Executable),
        Path.GetFileName(RpicamFeedPort.Executable)
    ];

    private readonly BenchGate _gate;
    private readonly Func<PiVitalsSampler> _makeSampler;
    private PiVitalsSampler? _sampler;

    /// <summary>The run's own, behind its own gate and into its own file.</summary>
    public BenchRun() : this(BenchGate.ForTheRun, MakeTheRunsSampler)
    {
    }

    /// <summary>One that is given its gate, and told how to make its sampler.</summary>
    internal BenchRun(BenchGate gate, Func<PiVitalsSampler> makeSampler)
    {
        _gate = gate;
        _makeSampler = makeSampler;
    }

    /// <summary>
    /// Starts following the Pi, on a bench run alone. If its first reading can't be kept this throws, and NUnit fails
    /// every test of the run.
    /// </summary>
    [OneTimeSetUp]
    public void Start()
    {
        if (!_gate.IsBenchRun) return;

        _sampler = _makeSampler();
        _sampler.Start();
    }

    /// <summary>
    /// Stops following the Pi, and throws when its vitals weren't all kept. NUnit only prints that and still counts the
    /// run as passed, so a whole run is known by the last row of its file.
    /// </summary>
    [OneTimeTearDown]
    public async Task StopAsync()
    {
        try
        {
            if (_sampler is not null) await _sampler.StopAsync();
        }
        finally
        {
            _sampler?.Dispose();
        }
    }

    /// <summary>A sampler of the machine this runs on.</summary>
    private static PiVitalsSampler MakeTheRunsSampler() =>
        new(new PiVitalsReader("/", WatchedPrograms), BenchMeasurements.ForTheRun, TimeProvider.System);
}
