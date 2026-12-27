namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;

/// <summary>
/// Holds a still back unless no camera program runs, whoever started it. The first still since our program started
/// waits a while for one that is still finishing, and every later one is answered at once.
/// </summary>
internal sealed class VacancyCheck(Func<RunningProgram?> find, TimeSpan leftoverWait, TimeProvider clock)
{
    /// <summary>How long the first still waits between two looks.</summary>
    private static readonly TimeSpan LookPeriod = TimeSpan.FromMilliseconds(250);

    private readonly ProgramWatch _watch = new(clock);

    /// <summary>Whether the first still has had its answer. The camera takes one still at a time.</summary>
    private bool _answered;

    /// <summary>
    /// Ends once a look has found no camera program, or fails naming the one it found, as in use or as one that can't
    /// end, or as a start failure when it couldn't look. Called off, it ends at once.
    /// </summary>
    public async Task EnsureVacantAsync(CancellationToken cancellationToken)
    {
        long? firstLookEndedAt = null;
        while (true)
        {
            var refusal = Look();

            // The wait counts from the first look's end, so that one and the last are as far apart as a stuck program
            // takes to be told from one that is finishing. The first look of a fresh program is its slowest.
            long since = firstLookEndedAt ??= clock.GetTimestamp();

            // A look can take long, so whoever asked may have left meanwhile, and then nothing is started for them.
            cancellationToken.ThrowIfCancellationRequested();

            // What the last look says counts, and that one comes when the wait is over, never before.
            var left = _answered ? TimeSpan.Zero : leftoverWait - clock.GetElapsedTime(since);
            if (refusal is null || left <= TimeSpan.Zero)
            {
                _answered = true;
                if (refusal is null) return;
                throw refusal;
            }

            await Task.Delay(left < LookPeriod ? left : LookPeriod, clock, cancellationToken);
        }
    }

    /// <summary>Looks once, and says why no still may be started now, or none when no camera program runs.</summary>
    public CaptureFailedException? Look()
    {
        try
        {
            if (find() is { } running) return _watch.Judge(running);

            _watch.SeeNone();
            return null;
        }
        catch (Exception failure)
        {
            // It can't tell, and a program is never started blind.
            return new CaptureFailedException(CameraCause.StartFailed, null, failure);
        }
    }
}
