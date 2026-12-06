namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// Knows whether one camera is turning, and to which angle, so only one pan reaches its motor at a time. A pan takes
/// the camera before it turns and frees it once it has stopped.
/// </summary>
/// <remarks>
/// Balking: a pan goes ahead only when the camera is still, and is refused at once otherwise, never queued. A motor
/// must never be told two things at once, and a caller that waited in a queue would turn the camera to an angle
/// chosen for a moment that has passed. Refused, it hears where the camera is going and asks again.
/// </remarks>
public sealed class CameraMotion
{
    private readonly Lock _gate = new();
    private bool _turning;
    private int _turningTo;

    /// <summary>Takes the camera for a pan to this angle, or gives the angle it is already turning to.</summary>
    public bool TryTake(int degrees, out int turningTo)
    {
        lock (_gate)
        {
            if (_turning)
            {
                turningTo = _turningTo;
                return false;
            }

            _turning = true;
            _turningTo = degrees;
            turningTo = degrees;
            return true;
        }
    }

    /// <summary>Frees the camera once its pan has stopped, however the pan ended.</summary>
    public void Free()
    {
        lock (_gate)
            _turning = false;
    }
}
