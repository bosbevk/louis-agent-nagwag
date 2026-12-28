using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes.Presence;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Presence;

/// <summary>
/// The sampler over the real presence driver and a heat sensor's line that goes high only for a moment, between two
/// samples: the movement is still said as someone sensed, and a line that fails before the sample leaves nobody sensed.
/// </summary>
public class ShortHighSampleTests
{
    /// <summary>How far the clock moves at a time, finer than any high here, so a read sees its own moment.</summary>
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(50);

    private static readonly TimeSpan LinesPeriod = PresenceLimits.Provisional.LinesPeriod;
    private static readonly TimeSpan SamplePeriod = new ControllerOptions().PresenceSamplePeriod;

    /// <summary>
    /// The slowest sampling a held sighting can bear, to one step of the clock: just under half the hold. It is slower
    /// than the setting may be.
    /// </summary>
    private static readonly TimeSpan SlowestPeriod = TimeSpan.FromMilliseconds(950);

    private FakeTimeProvider _clock = null!;
    private PretendSensorLine _pir = null!;
    private PretendSensorLine _radarOut = null!;
    private PresenceSensorDriver _driver = null!;
    private HealthRegister _register = null!;
    private CameraStates _states = null!;
    private RecordingLogger<PresenceSampler> _logger = null!;
    private CancellationTokenSource _stopping = null!;
    private CountedSamples _samples = null!;
    private Task _sampling = null!;
    private TimeSpan _passed;

    /// <summary>A driver started on two low lines, its health checked once, ready to be sampled.</summary>
    [SetUp]
    public async Task StartTheDriverAsync()
    {
        _clock = new FakeTimeProvider(ControllerRig.NineAtNight);
        _pir = new PretendSensorLine();
        _radarOut = new PretendSensorLine();
        _sampling = Task.CompletedTask;
        _passed = TimeSpan.Zero;
        _driver = new PresenceSensorDriver(_pir, _radarOut, new PretendRadarPort(), PresenceLimits.Provisional,
            new PresenceLog(NullLogger<PresenceLog>.Instance), _clock);
        await _driver.QualifyAsync(CancellationToken.None);

        // The radar never sends a frame, so its half never counts, and only the heat sensor can say anything.
        var sensors = new HealthRegister.Source(_driver, IPresenceSensor.Parts);
        _register = new HealthRegister(DeviceProfile.Camera, [sensors], NullLogger<HealthRegister>.Instance);
        await _register.RefreshAsync(CancellationToken.None);

        _states = new CameraStates(_clock);
        _logger = new RecordingLogger<PresenceSampler>();
        _stopping = new CancellationTokenSource();
    }

    /// <summary>Stops the sampler, then lets the driver go.</summary>
    [TearDown]
    public async Task StopSamplingAsync()
    {
        await EndTheSamplerAsync();
        await _driver.DisposeAsync();
        _states.Dispose();
        _stopping.Dispose();
    }

    /// <summary>
    /// A high of 150 ms that begins and ends between two samples is said at the next one as someone sensed, by the heat
    /// sensor alone.
    /// </summary>
    [Test]
    public async Task AShortHigh_BetweenTwoSamples_IsSaidAsSomeoneSensed()
    {
        StartSampling(SamplePeriod);

        await PulseAsync(TimeSpan.FromMilliseconds(100));
        await PassUntilAsync(SamplePeriod);
        await ControllerRig.UntilAsync(() => _logger.Lines.Count > 0, "The short high's line");

        Assert.That(_logger.Lines, Is.EqualTo(SensedByTheHeatSensor()));
    }

    /// <summary>
    /// The slowest sampling the hold can bear still says a short high that begins just after a sample: at the next one,
    /// 750 ms after the line fell.
    /// </summary>
    [Test]
    public async Task AShortHighJustAfterASample_IsSaidAtTheNext_AtTheSlowestPeriod()
    {
        StartSampling(SlowestPeriod);

        await PulseAsync(TimeSpan.FromMilliseconds(1000));
        await PassUntilAsync(SlowestPeriod * 2 - Step);
        var linesBeforeTheSample = _logger.Lines.Count;
        await PassUntilAsync(SlowestPeriod * 2);
        await ControllerRig.UntilAsync(() => _logger.Lines.Count > 0, "The short high's line");

        Assert.That((linesBeforeTheSample, _logger.Lines), Is.EqualTo((0, SensedByTheHeatSensor())));
    }

    /// <summary>
    /// A line that fails before the next sample takes the held sighting away with it: the sensor is marked down, and
    /// no sample says anybody was sensed.
    /// </summary>
    [Test]
    public async Task ALineThatFails_BeforeTheSample_LeavesNobodySensed()
    {
        StartSampling(SamplePeriod);

        await PulseAsync(TimeSpan.FromMilliseconds(100));
        _pir.FailReads();
        await PassUntilAsync(SamplePeriod);
        await ControllerRig.UntilAsync(() => HeatHealth().Reason is not null, "The heat sensor's fault");
        await PassUntilAsync(SamplePeriod * 4);
        await EndTheSamplerAsync();

        Assert.Multiple(() =>
        {
            Assert.That(HeatHealth(),
                Is.EqualTo(new PartHealth(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.NoResponse)));
            Assert.That(_logger.Lines, Is.Empty);
        });
    }

    /// <summary>Runs the sampler over the driver, one sample each period from now.</summary>
    private void StartSampling(TimeSpan period)
    {
        var calls = new PartCalls(_register, new OverdueCalls(_clock, NullLogger<OverdueCalls>.Instance), camera: null);
        var options = new ControllerOptions { PresenceSamplePeriod = period };
        _samples = new CountedSamples(_driver, period);
        var sampler = new PresenceSampler(_samples, new PresenceEvidence(_register), calls, OpenPace.CreateSigns(),
            _register, _states, new ControlQueue(),
Options.Create(options), Options.Create(new PresenceOptions()), _clock, _logger);
        _sampling = sampler.RunAsync(_stopping.Token);
    }

    /// <summary>The one line the log should hold: someone sensed, by the heat sensor alone.</summary>
    private (LogLevel, string)[] SensedByTheHeatSensor()
    {
        var changed = new PresenceChangedHoles(PresenceChange.Sensed.Wire(), _states.Current,
            HalfEvidence.NotCounted.Wire(), HalfEvidence.Seen.Wire());
        return [(LogLevel.Information, MessageText.Format(ControllerMessage.PresenceChanged, changed))];
    }

    /// <summary>The heat sensor's line goes high that long after the start and falls 150 ms later.</summary>
    private async Task PulseAsync(TimeSpan sinceTheStart)
    {
        await PassUntilAsync(sinceTheStart);
        _pir.Set(true);
        await PassUntilAsync(sinceTheStart + TimeSpan.FromMilliseconds(150));
        _pir.Set(false);
    }

    /// <summary>
    /// Moves the clock to that long after the start, and at each step waits until every read of the lines and every
    /// sample due by then has ended, so the clock never runs past the deadline of a sample still on its way.
    /// </summary>
    private async Task PassUntilAsync(TimeSpan sinceTheStart)
    {
        while (_passed < sinceTheStart)
        {
            _clock.Advance(Step);
            _passed += Step;

            // The start read both lines once, and each has a loop of its own since, so both are waited for.
            var due = 1 + (int)(_passed / LinesPeriod);
            await ControllerRig.UntilAsync(() => _pir.Reads >= due && _radarOut.Reads >= due, "A read of the lines");
            await ControllerRig.UntilAsync(() => _samples.HasEndedAllBy(_passed), "A sample's end");
        }
    }

    /// <summary>How the register holds the heat sensor now.</summary>
    private PartHealth HeatHealth() => _register.Parts.Single(health => health.Part == DevicePart.HeatSensor);

    /// <summary>Stops the sampler and waits for its end, which its own stop is.</summary>
    private async Task EndTheSamplerAsync()
    {
        await _stopping.CancelAsync();
        await _sampling.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    /// <summary>The driver as the sampler reads it, one sample a period, counting each read that has ended.</summary>
    private sealed class CountedSamples(PresenceSensorDriver driver, TimeSpan period) : IPresenceSensor
    {
        private int _ended;

        /// <inheritdoc />
        public double RadarReachMetres => driver.RadarReachMetres;

        /// <summary>Whether every sample due that long after the start has been read, or has failed.</summary>
        public bool HasEndedAllBy(TimeSpan sinceTheStart) =>
            Volatile.Read(ref _ended) >= (int)(sinceTheStart / period);

        /// <inheritdoc />
        public async Task<PresenceReading> ReadAsync(CancellationToken cancellationToken)
        {
            try
            {
                return await driver.ReadAsync(cancellationToken);
            }
            finally
            {
                Interlocked.Increment(ref _ended);
            }
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
            driver.CheckHealthAsync(cancellationToken);
    }
}
