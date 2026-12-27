using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence;

/// <summary>
/// A failed presence sample, a part's own fault too, is no evidence either way: it wakes nothing and ends no visit,
/// and the controller runs on. Three in a row report sampling failing, and a streak is logged at most once as it
/// starts and once as it ends.
/// </summary>
public class SamplingFailureTests
{
    /// <summary>A driver's words holding a path, a host, a line break, a forged log line and a terminal code.</summary>
    private const string Leaky = "lost /dev/ttyS2 on camera-07\r\nfail: forged line\e[2J";

    /// <summary>The most time a test lets pass for the sampler's report to change.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private ControllerRig _rig = null!;

    /// <summary>A test's own controller, fresh each time.</summary>
    [SetUp]
    public void SetUp() => _rig = new ControllerRig();

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>
    /// Samples that fail while the radar would say someone is a metre away wake nothing, and the controller runs on.
    /// </summary>
    [Test]
    public async Task FailedSamples_WakeNothing_AndTheControllerRunsOn()
    {
        await _rig.StartWatchingAsync();

        _rig.Presence.FailWith(new IOException(Leaky));
        await _rig.ReadForAsync(Radar(1), TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(_rig.States.Current, Is.EqualTo(Watching));
            Assert.That(_rig.Ledger.Driving, Is.Null);
            Assert.That(_rig.Running!.IsCompleted, Is.False);
        });
    }

    /// <summary>
    /// A stretch of failed samples is nothing known, never nobody there: once the sensors read again and say nobody,
    /// the visit ends only a whole window later.
    /// </summary>
    [Test]
    public async Task AStretchOfFailedSamples_IsNoAbsence_TheWindowStartsAgainAfterIt()
    {
        await _rig.StartWatchingAsync();
        await ReadUntilAsync(Radar(4), () => _rig.States.Current == Detection, "Detection", Patience);

        _rig.Presence.FailWith(new IOException(Leaky));
        await _rig.ReadForAsync(Radar(4), TimeSpan.FromSeconds(15));
        _rig.Presence.StopFailing();
        var gone = await ReadUntilAsync(
            Nobody(), () => _rig.States.Current == Recovery, "Recovery", TimeSpan.FromSeconds(20));

        Assert.That(gone, Is.InRange(TimeSpan.FromSeconds(9.5), TimeSpan.FromSeconds(11)));
    }

    /// <summary>
    /// A failure streak is logged once as it starts, its words cleaned onto one line, and once as the sensors read
    /// again.
    /// </summary>
    [Test]
    public async Task AFailureStreak_IsLoggedOnceAsItStarts_AndOnceAsItEnds()
    {
        var failure = new IOException(Leaky);
        await _rig.StartWatchingAsync();

        _rig.Presence.FailWith(failure);
        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(3));
        _rig.Presence.StopFailing();
        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(1));

        var failing = new PresenceSamplingFailedHoles(DiagnosticText.From(failure));
        Assert.Multiple(() =>
        {
            Assert.That(_rig.SamplerLogger.Lines,
                Is.EqualTo(new[]
                {
                    (LogLevel.Warning, MessageText.Format(ControllerMessage.PresenceSamplingFailed, failing)),
                    (LogLevel.Information, MessageText.Template(ControllerMessage.PresenceSamplingRecovered))
                }));
            Assert.That(_rig.SamplerLogger.Lines[0].Text.Any(char.IsControl), Is.False);
        });
    }

    /// <summary>
    /// Three failed samples in a row report presence sampling failing for the radar and the heat sensor, beside their
    /// last health, which stays ok; the next reading clears it.
    /// </summary>
    [Test]
    public async Task ThreeFailedSamplesInARow_ReportSamplingFailing_UntilOneReads()
    {
        await _rig.StartWatchingAsync();

        _rig.Presence.FailWith(new IOException(Leaky));
        var reported = await ReadUntilAsync(Nobody(), () => Monitoring().Count > 0, "Sampling failing", Patience);
        var fault = Monitoring().Single();
        var radar = _rig.Register.Parts.Single(health => health.Part == DevicePart.Radar);
        _rig.Presence.StopFailing();
        await ReadUntilAsync(Nobody(), () => Monitoring().Count == 0, "Sampling seen again", Patience);

        Assert.Multiple(() =>
        {
            Assert.That(reported, Is.InRange(TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(2)));
            Assert.That(fault.Monitor, Is.EqualTo(MonitoringKind.PresenceSampling));
            Assert.That(fault.Parts, Is.EqualTo((DevicePart[])[DevicePart.Radar, DevicePart.HeatSensor]));
            Assert.That(radar, Is.EqualTo(PartHealth.Ok(DevicePart.Radar)));
        });
    }

    /// <summary>
    /// A driver's own cancellation, when nobody stopped the service, is a failed sample like any other: the
    /// controller runs on and says so.
    /// </summary>
    [Test]
    public async Task ADriversOwnCancellation_IsAFailedSample()
    {
        await _rig.StartWatchingAsync();

        _rig.Presence.FailWith(new OperationCanceledException(Leaky));
        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(_rig.Running!.IsCompleted, Is.False);
            Assert.That(_rig.SamplerLogger.Lines.Select(line => line.Level), Is.EqualTo(new[] { LogLevel.Warning }));
        });
    }

    /// <summary>
    /// Three reads in a row that fault the radar leave the heat sensor unheard too, so sampling is reported failing
    /// for both, with one warning, and the radar is down for its own reason.
    /// </summary>
    [Test]
    public async Task ThreeReadsThatFaultAPart_ReportSamplingFailing_WithOneWarning()
    {
        var fault = RadarFault();
        await _rig.StartWatchingAsync();

        await SampleAsync(fault, fault, fault);
        await UntilAsync(() => Monitoring().Count > 0 && _rig.SamplerLogger.Lines.Count > 0, "Sampling failing");

        var radar = _rig.Register.Parts.Single(health => health.Part == DevicePart.Radar);
        Assert.Multiple(() =>
        {
            Assert.That(Monitoring().Single().Monitor, Is.EqualTo(MonitoringKind.PresenceSampling));
            Assert.That(Monitoring().Single().Parts,
                Is.EqualTo((DevicePart[])[DevicePart.Radar, DevicePart.HeatSensor]));
            Assert.That(_rig.SamplerLogger.Lines, Is.EqualTo(new[] { Warning(fault) }));
            Assert.That(radar.Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(_rig.Running!.IsCompleted, Is.False);
        });
    }

    /// <summary>One read that faults a part, then good ones: nothing is reported or logged of sampling.</summary>
    [Test]
    public async Task OneReadThatFaultsAPart_SaysNothingOfSampling()
    {
        await _rig.StartWatchingAsync();

        await SampleAsync(RadarFault(), null, null);

        Assert.Multiple(() =>
        {
            Assert.That(Monitoring(), Is.Empty);
            Assert.That(_rig.SamplerLogger.Lines, Is.Empty);
        });
    }

    /// <summary>One late read, then good ones: nothing is reported or logged of sampling.</summary>
    [Test]
    public async Task OneLateRead_SaysNothingOfSampling()
    {
        await _rig.StartWatchingAsync();

        await SampleAsync(new DriverTimedOutException(IPresenceSensor.Parts), null, null);

        Assert.Multiple(() =>
        {
            Assert.That(Monitoring(), Is.Empty);
            Assert.That(_rig.SamplerLogger.Lines, Is.Empty);
        });
    }

    /// <summary>A part's fault, then an error naming no part: the warning comes at that second sample.</summary>
    [Test]
    public async Task APartsFault_ThenAnErrorNamingNoPart_WarnsAtTheSecondSample()
    {
        var unnamed = new IOException("the sensors' link broke");
        await _rig.StartWatchingAsync();

        await SampleAsync(RadarFault(), unnamed);
        await UntilAsync(() => _rig.SamplerLogger.Lines.Count > 0, "The warning");

        Assert.That(_rig.SamplerLogger.Lines, Is.EqualTo(new[] { Warning(unnamed) }));
    }

    /// <summary>Two part's faults count, so an error naming no part after them is the third failed sample.</summary>
    [Test]
    public async Task TwoPartsFaults_ThenAnErrorNamingNoPart_ReportSamplingFailing()
    {
        await _rig.StartWatchingAsync();

        await SampleAsync(RadarFault(), RadarFault(), new IOException("the sensors' link broke"));
        await UntilAsync(() => Monitoring().Count > 0, "Sampling failing");

        Assert.That(Monitoring().Single().Monitor, Is.EqualTo(MonitoringKind.PresenceSampling));
    }

    /// <summary>
    /// A radar that faults one read and then answers for five, three times over, never adds up to a failing streak.
    /// </summary>
    [Test]
    public async Task LoneFaultsWithGoodReadsBetween_NeverAddUp()
    {
        await _rig.StartWatchingAsync();

        for (var time = 0; time < 3; time++)
            await SampleAsync(RadarFault(), null, null, null, null, null);

        var radar = _rig.Register.Parts.Single(health => health.Part == DevicePart.Radar);
        Assert.Multiple(() =>
        {
            Assert.That(Monitoring(), Is.Empty);
            Assert.That(_rig.SamplerLogger.Lines, Is.Empty);
            Assert.That(radar.Reason, Is.EqualTo(PartReason.NoResponse));
        });
    }

    /// <summary>
    /// Two failing streaks with a lone fault between them: each is warned once and ended once, and the fault says
    /// nothing.
    /// </summary>
    [Test]
    public async Task ASecondStreak_IsWarnedAgain_AndALoneFaultBetweenSaysNothing()
    {
        var first = new IOException("the sensors' link broke");
        var second = new TimeoutException("the sensors' link is slow");
        await _rig.StartWatchingAsync();

        await SampleAsync(first, null, RadarFault(), null, second, null, null);
        await UntilAsync(() => _rig.SamplerLogger.Lines.Count >= 4, "Both streaks");

        var recovered =
            (LogLevel.Information, MessageText.Template(ControllerMessage.PresenceSamplingRecovered));
        Assert.That(_rig.SamplerLogger.Lines,
            Is.EqualTo(new[] { Warning(first), recovered, Warning(second), recovered }));
    }

    /// <summary>
    /// A fault the presence driver names for a part it wasn't asked about, the speaker, is a failed sample: it marks no
    /// part down, three in a row report sampling failing for the radar and the heat sensor, and the streak is logged
    /// once.
    /// </summary>
    [Test]
    public async Task AFaultForAPartNotSampled_IsAFailedSample()
    {
        await _rig.StartWatchingAsync();

        _rig.Presence.FailWith(new PartFailedException(DevicePart.Speaker, PartReason.NoResponse, Leaky));
        await ReadUntilAsync(Nobody(), () => Monitoring().Count > 0, "Sampling failing", Patience);
        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(3));

        Assert.Multiple(() =>
        {
            Assert.That(Monitoring().Single().Parts,
                Is.EqualTo((DevicePart[])[DevicePart.Radar, DevicePart.HeatSensor]));
            Assert.That(_rig.Register.Parts.Select(health => health.Condition),
                Has.None.EqualTo(PartCondition.Unavailable));
            Assert.That(_rig.SamplerLogger.Lines.Select(line => line.Level), Is.EqualTo(new[] { LogLevel.Warning }));
        });
    }

    /// <summary>
    /// A stretch of faults for a part not sampled is no absence: someone sensed stays sensed through fifteen seconds
    /// of them.
    /// </summary>
    [Test]
    public async Task AStretchOfFaultsForAPartNotSampled_IsNoAbsence()
    {
        await _rig.StartWatchingAsync();
        await ReadUntilAsync(Radar(4), () => _rig.States.Current == Detection, "Detection", Patience);

        _rig.Presence.FailWith(new PartFailedException(DevicePart.Speaker, PartReason.NoResponse));
        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(15));

        Assert.That(_rig.States.Current, Is.EqualTo(Detection));
    }

    /// <summary>A read's fault of the radar.</summary>
    private static PartFailedException RadarFault() => new(DevicePart.Radar, PartReason.NoResponse, Leaky);

    /// <summary>The sampler's warning of a streak this failure is told in.</summary>
    private static (LogLevel, string) Warning(Exception failure)
    {
        var failing = new PresenceSamplingFailedHoles(DiagnosticText.From(failure));
        return (LogLevel.Warning, MessageText.Format(ControllerMessage.PresenceSamplingFailed, failing));
    }

    /// <summary>Waits, in real time and without moving the clock, for the sampler to say or report it.</summary>
    private static Task UntilAsync(Func<bool> holds, string what) => ControllerRig.UntilAsync(holds, what);

    /// <summary>
    /// The sensors read this a sample at a time, each read ended before the clock moves on, until this holds, and
    /// answers how much of the clock's time that took.
    /// </summary>
    private async Task<TimeSpan> ReadUntilAsync(PresenceReading reading, Func<bool> holds, string what, TimeSpan most)
    {
        var from = _rig.Clock.GetUtcNow();
        while (!holds())
        {
            Assert.That(_rig.Clock.GetUtcNow() - from, Is.LessThanOrEqualTo(most), $"{what} never came.");
            await _rig.ReadOnceAsync(reading);

            // What a reading says is heard a moment after the read ends.
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }

        return _rig.Clock.GetUtcNow() - from;
    }

    /// <summary>
    /// One sample for each of these, failing with it or reading nobody where there is none, each read before the next.
    /// </summary>
    private async Task SampleAsync(params Exception?[] failures)
    {
        foreach (var failure in failures)
        {
            if (failure is null)
                _rig.Presence.StopFailing();
            else
                _rig.Presence.FailWith(failure);
            await _rig.ReadOnceAsync(Nobody());
        }
    }

    /// <summary>Each way of watching that fails now, as the register reports it.</summary>
    private IReadOnlyList<MonitoringFault> Monitoring() =>
        _rig.Register.Report(_rig.States.Current, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread).Monitoring;
}
