using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Qualification;
using Nagwag.Devices.Service.Messages.Qualification.Holes;
using Nagwag.Devices.Service.Messages.Qualification.Holes.LeftOut;

namespace Nagwag.Devices.Service.Hosting.Qualification;

/// <summary>
/// Has every driver that must prove itself do so at the start, side by side, each within its deadline on the device's
/// clock. The start goes on without a driver that misses it or breaks: the camera and the presence sensors come back
/// once they work, and any other driver's parts are held until the program stops, lights held dark too.
/// </summary>
/// <remarks>
/// Bulkhead: each driver's trouble ends with its own parts, so one that hangs or breaks takes neither the start nor
/// another driver down with it. Without it, nothing starts an Eye again whose start one driver ended.
/// Fail safe: nobody can tell how far a broken proof came, so its lights go to the state that harms nobody, dark.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class StartupQualification(
    IReadOnlyList<QualifyingDriver> drivers,
    PartCalls calls,
    HealthRegister register,
    LightsInhibit inhibit,
    IOptions<QualificationOptions> options,
    TimeProvider time,
    ILogger<StartupQualification> logger)
{
    private readonly Lock _gate = new();
    private readonly List<Task> _abandoned = [];
    private readonly HashSet<IQualifies> _qualified = [];

    /// <summary>
    /// Whether this driver qualified in this start, in time or in an attempt that finished past its deadline, so its
    /// own work may be running and its stop is owed.
    /// </summary>
    public bool HasQualified(IQualifies driver)
    {
        lock (_gate)
            return _qualified.Contains(driver);
    }

    /// <summary>
    /// Qualifies every driver, and ends once each has qualified, failed for its part, broken, or missed its deadline.
    /// The caller's cancellation stops the wait, and its attempts are kept as abandoned.
    /// </summary>
    public Task RunAsync(CancellationToken cancellationToken) =>
        Task.WhenAll(drivers.Select(driver => QualifyAsync(driver, cancellationToken)));

    /// <summary>Ends once every abandoned attempt has ended and been logged.</summary>
    public Task AbandonedEndedAsync()
    {
        lock (_gate)
            return Task.WhenAll(_abandoned);
    }

    /// <summary>
    /// One driver's qualification through the part calls, so a fault it reports marks its part down at once; walked
    /// away from at the deadline whether or not the driver honours its token.
    /// </summary>
    private async Task QualifyAsync(QualifyingDriver driver, CancellationToken cancellationToken)
    {
        // The attempt runs on a thread of its own, so a driver that blocks the thread it was called on holds neither
        // the start's deadline nor the next driver's qualification.
        var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var qualifying = Task.Run(() => calls.RunAsync(driver.Parts, driver.Driver.QualifyAsync, attempt.Token),
            CancellationToken.None);
        var deadline = driver.OwnDeadline ?? options.Value.Deadline;
        try
        {
            await qualifying.WaitAsync(deadline, time, cancellationToken);
            attempt.Dispose();
            MarkQualified(driver.Driver);
        }
        catch (PartFailedException)
        {
            // The part calls have marked its part down already; the start goes on without it. Lights that failed their
            // proof never began their own watch, so nothing else would darken them.
            attempt.Dispose();
            await HoldDarkAsync(driver.Driver);
        }
        catch (TimeoutException missed) when (!IsOwnFailure(qualifying, missed))
        {
            // The driver's token is cancelled as this returns, so a late success counts for nothing. What the driver
            // does then isn't waited for, since it may hang or throw.
            _ = attempt.CancelAsync();
            LeaveOut(driver, PartReason.DriverTimedOut);
            await HoldDarkAsync(driver.Driver);
            logger.LogWarning("{Abandoned}", AbandonedLine(driver, deadline));
            Keep(qualifying, driver, attempt);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Keep(qualifying, driver, attempt);
            throw;
        }
        catch (Exception broke) when (!cancellationToken.IsCancellationRequested)
        {
            // Whatever it was, it came out of this driver's own attempt, so it is this driver's failure alone. During
            // a stop it still ends the start.
            attempt.Dispose();
            LeaveOut(driver, PartReason.NoResponse);
            await HoldDarkAsync(driver.Driver);
            var attemptBroke = new AttemptBrokeHoles(HealthLines.Named(driver.Parts), DiagnosticText.From(broke));
            logger.LogWarning("{Broke}", MessageText.Format(QualificationMessage.AttemptBroke, attemptBroke));
        }
    }

    /// <summary>
    /// Whether the driver itself threw this, rather than the wait for it. An attempt that ended in the very moment its
    /// deadline passed threw nothing of the kind, and is late.
    /// </summary>
    private static bool IsOwnFailure(Task qualifying, TimeoutException thrown) =>
        ReferenceEquals(qualifying.Exception?.InnerException, thrown);

    /// <summary>
    /// Takes a driver's parts down for a start that goes on without it: a camera that owes trials until one has come
    /// back, the presence sensors until they read well, and any other driver's for as long as the program runs.
    /// </summary>
    private void LeaveOut(QualifyingDriver driver, PartReason reason)
    {
        switch (driver.Driver)
        {
            // The camera is told before the mark, so a health check begun after it finds a driver that knows already.
            case IProvesAgain camera:
                camera.KeepTimeout(driver.Parts);
                MarkDown(driver.Parts, reason);
                return;

            // Its sensors' health rests on what they really read, so the next check that finds one well lets it in.
            case IPresenceSensor:
                MarkDown(driver.Parts, reason);
                return;

            // Nobody can tell how far any other proof came, so nothing its driver says later counts.
            default:
                register.Hold(driver.Parts, reason);
                return;
        }
    }

    /// <summary>Marks each of these parts down, until its driver's health check says otherwise.</summary>
    private void MarkDown(IReadOnlyList<DevicePart> parts, PartReason reason)
    {
        foreach (var part in parts)
            register.MarkDown(part, reason);
    }

    /// <summary>
    /// Holds the lights dark when they are the driver left out. An inhibit that fails is logged, and the start goes on.
    /// </summary>
    private async Task HoldDarkAsync(IQualifies driver)
    {
        if (driver is not IInfraredLights)
            return;

        try
        {
            await inhibit.AssertAsync();
        }
        catch (Exception failure)
        {
            // The lights stay down whatever came of this, and the stop asserts the inhibit once more.
            var failed = new LightsNotHeldDarkHoles(DiagnosticText.From(failure));
            logger.LogError("{Dark}", MessageText.Format(QualificationMessage.LightsNotHeldDark, failed));
        }
    }

    /// <summary>The line for a driver walked away from at this deadline, saying how long its parts are down.</summary>
    private static string AbandonedLine(QualifyingDriver driver, TimeSpan deadline)
    {
        var named = HealthLines.Named(driver.Parts);
        switch (driver.Driver)
        {
            case IProvesAgain:
                var untilATrial = new AttemptAbandonedUntilATrialHoles(named, deadline);
                return MessageText.Format(QualificationMessage.AttemptAbandonedUntilATrial, untilATrial);
            case IPresenceSensor:
                var untilSeenWell = new AttemptAbandonedUntilSeenWellHoles(named, deadline);
                return MessageText.Format(QualificationMessage.AttemptAbandonedUntilSeenWell, untilSeenWell);
            default:
                var abandoned = new AttemptAbandonedHoles(named, deadline);
                return MessageText.Format(QualificationMessage.AttemptAbandoned, abandoned);
        }
    }

    /// <summary>Remembers a driver that qualified, so the stop knows it owes it one.</summary>
    private void MarkQualified(IQualifies driver)
    {
        lock (_gate)
            _qualified.Add(driver);
    }

    /// <summary>
    /// Keeps an abandoned attempt until it ends, logs how it ended once, and then lets it go. A driver that still
    /// qualified past its deadline is remembered, so the stop ends what it runs, though its parts stay down.
    /// </summary>
    private void Keep(Task qualifying, QualifyingDriver driver, CancellationTokenSource attempt)
    {
        var ended = qualifying.ContinueWith(done =>
        {
            // One that was called off may still be telling its driver so, and has nothing left that must be freed.
            if (!attempt.IsCancellationRequested)
                attempt.Dispose();
            if (done.IsCompletedSuccessfully)
                MarkQualified(driver.Driver);
            LogEnd(done, driver.Parts);
        }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        lock (_gate)
            _abandoned.Add(ended);
    }

    /// <summary>Logs how an abandoned attempt ended: finished too late, or with its failure, cleaned.</summary>
    private void LogEnd(Task done, IReadOnlyList<DevicePart> parts)
    {
        var named = HealthLines.Named(parts);
        if (done.IsCompletedSuccessfully)
        {
            var finished = new AbandonedAttemptFinishedHoles(named);
            var line = MessageText.Format(QualificationMessage.AbandonedAttemptFinished, finished);
            logger.LogInformation("{Ended}", line);
            return;
        }

        // A driver that honoured its cancelled token ended with no exception of its own, so its cancellation is named.
        var failure = done.Exception?.InnerException ?? new OperationCanceledException();
        var failed = new AbandonedAttemptFailedHoles(named, DiagnosticText.From(failure));
        logger.LogWarning("{Ended}", MessageText.Format(QualificationMessage.AbandonedAttemptFailed, failed));
    }
}
