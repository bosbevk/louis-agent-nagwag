namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;

/// <summary>
/// Follows the camera program in the way from one look to the next, and says whether it uses the camera or can't end
/// any more.
/// </summary>
/// <remarks>
/// Every program holds no memory for a moment as it ends, so one look alone never says that it is stuck.
/// </remarks>
internal sealed class ProgramWatch(TimeProvider clock)
{
    /// <summary>How far apart two looks at a program without memory are, at least, before it is stuck.</summary>
    private static readonly TimeSpan StuckAfter = TimeSpan.FromSeconds(5);

    private readonly Lock _gate = new();

    // The program the last look found, with the memory it held when it was first seen.
    private RunningProgram? _last;
    private long? _firstBytes;

    // The first of the looks in a row that found it without memory, or none when the last one didn't.
    private long? _emptySince;

    /// <summary>Hears that a look found no program at all.</summary>
    public void SeeNone()
    {
        lock (_gate)
            (_last, _emptySince) = (null, null);
    }

    /// <summary>
    /// Takes the program one look found, and gives why nothing may be started beside it: it couldn't be ended, or it
    /// uses the camera, as one does whose memory or start nobody can read.
    /// </summary>
    public CaptureFailedException Judge(RunningProgram found)
    {
        lock (_gate)
        {
            bool isSecondLook = found.IsTheSameAs(_last);
            if (!isSecondLook) (_firstBytes, _emptySince) = (found.MemoryBytes, null);
            _last = found;

            long now = clock.GetTimestamp();
            _emptySince = found.MemoryBytes == 0 ? _emptySince ?? now : null;
            bool isStuck = _emptySince is { } since && clock.GetElapsedTime(since, now) >= StuckAfter;

            return new CaptureFailedException(isStuck ? CameraCause.Unreapable : CameraCause.HeldElsewhere, found.Line)
            {
                Program = new SeenProgram(found.Name, found.Id, _firstBytes, isSecondLook ? found.MemoryBytes : null)
            };
        }
    }
}
