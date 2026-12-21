using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Qualification;
using Nagwag.Devices.Service.Messages.Qualification.Holes;

namespace Nagwag.Devices.Service.Hosting.Qualification;

/// <summary>
/// Has every driver that must prove itself do so at the start, side by side, each within the deadline on the device's
/// clock. A driver that misses it is walked away from and its parts held as timed out, so one hung driver can neither
/// hold the start nor another driver.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class StartupQualification(
    IReadOnlyList<QualifyingDriver> drivers,
    PartCalls calls,
    HealthRegister register,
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
    /// Qualifies every driver, and ends once each has qualified, failed for its part, or missed its deadline. The
    /// caller's cancellation stops the wait, and its attempts are kept as abandoned.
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
        var deadline = options.Value.Deadline;
        try
        {
            await qualifying.WaitAsync(deadline, time, cancellationToken);
            attempt.Dispose();
            MarkQualified(driver.Driver);
        }
        catch (PartFailedException)
        {
            // The part calls have marked its part down already; the start goes on without it.
            attempt.Dispose();
        }
        catch (TimeoutException) when (!qualifying.IsCompleted)
        {
            // The driver keeps the token it was given, cancelled now, so a late success counts for nothing; its parts
            // are held whatever it does next.
            await attempt.CancelAsync();
            register.HoldTimedOut(driver.Parts);
            var abandoned = new AttemptAbandonedHoles(HealthLines.Named(driver.Parts), deadline);
            logger.LogWarning("{Abandoned}", MessageText.Format(QualificationMessage.AttemptAbandoned, abandoned));
            Keep(qualifying, driver, attempt);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Keep(qualifying, driver, attempt);
            throw;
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
    /// qualified past its deadline is remembered, so the stop ends what it runs, though its parts stay held.
    /// </summary>
    private void Keep(Task qualifying, QualifyingDriver driver, CancellationTokenSource attempt)
    {
        var ended = qualifying.ContinueWith(done =>
        {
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
