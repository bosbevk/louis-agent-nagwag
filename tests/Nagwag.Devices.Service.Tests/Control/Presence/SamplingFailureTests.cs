using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence;

/// <summary>
/// A presence sample that fails with no part at fault is no evidence either way: it wakes nothing, ends no visit and
/// counts as nothing known, the controller runs on, and the failure is logged once as it starts and once as it ends.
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
        _rig.Presence.Sense(Radar(1));
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(5));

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
        await _rig.SenseUntilAsync(Radar(4), Detection);

        _rig.Presence.FailWith(new IOException(Leaky));
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(15));
        _rig.Presence.Sense(Nobody());
        _rig.Presence.StopFailing();
        var gone = await _rig.PassTimeUntilAsync(Recovery, TimeSpan.FromSeconds(20));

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
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(3));
        _rig.Presence.StopFailing();
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(1));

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
        var reported = await _rig.PassTimeUntilAsync(() => Monitoring().Count > 0, "Sampling failing", Patience);
        var fault = Monitoring().Single();
        var radar = _rig.Register.Parts.Single(health => health.Part == DevicePart.Radar);
        _rig.Presence.StopFailing();
        await _rig.PassTimeUntilAsync(() => Monitoring().Count == 0, "Sampling seen again", Patience);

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
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(_rig.Running!.IsCompleted, Is.False);
            Assert.That(_rig.SamplerLogger.Lines.Select(line => line.Level), Is.EqualTo(new[] { LogLevel.Warning }));
        });
    }

    /// <summary>A part's own fault is the part's to tell, marked down on the register, not sampling's.</summary>
    [Test]
    public async Task APartsOwnFault_IsThePartsToTell_NotSamplings()
    {
        await _rig.StartWatchingAsync();

        _rig.Presence.FailWith(new PartFailedException(DevicePart.Radar, PartReason.NoResponse, Leaky));
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(3));

        var radar = _rig.Register.Parts.Single(health => health.Part == DevicePart.Radar);
        Assert.Multiple(() =>
        {
            Assert.That(_rig.SamplerLogger.Lines, Is.Empty);
            Assert.That(Monitoring(), Is.Empty);
            Assert.That(radar.Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(_rig.Running!.IsCompleted, Is.False);
        });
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
        await _rig.PassTimeUntilAsync(() => Monitoring().Count > 0, "Sampling failing", Patience);
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(3));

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
        await _rig.SenseUntilAsync(Radar(4), Detection);

        _rig.Presence.FailWith(new PartFailedException(DevicePart.Speaker, PartReason.NoResponse));
        _rig.Presence.Sense(Nobody());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(15));

        Assert.That(_rig.States.Current, Is.EqualTo(Detection));
    }

    /// <summary>Each way of watching that fails now, as the register reports it.</summary>
    private IReadOnlyList<MonitoringFault> Monitoring() =>
        _rig.Register.Report(_rig.States.Current, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread).Monitoring;
}
