using System.Diagnostics.CodeAnalysis;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// Knows what one camera is busy with, a turn or a picture, so it does one job at a time. A job takes the camera
/// before it starts and frees it once it has ended.
/// </summary>
/// <remarks>
/// Balking: a job goes ahead only when the camera is free, and is refused at once otherwise, never queued. A motor
/// must never be told two things at once, a picture taken mid-turn shows neither angle, and a caller that waited in
/// a queue would act on a moment that has passed. Refused, it hears what the camera is doing and asks again.
/// </remarks>
public sealed class CameraWork
{
    private readonly Lock _gate = new();
    private CameraJob? _underWay;

    /// <summary>Takes the camera for this job, or says what it is already busy with.</summary>
    public bool TryTake(CameraJob job, [MaybeNullWhen(true)] out CameraBusy busy)
    {
        lock (_gate)
        {
            if (_underWay is { } underWay)
            {
                busy = new CameraBusy(underWay);
                return false;
            }

            _underWay = job;
            busy = null;
            return true;
        }
    }

    /// <summary>Frees the camera once its job has ended, however it ended.</summary>
    public void Free()
    {
        lock (_gate)
            _underWay = null;
    }
}
