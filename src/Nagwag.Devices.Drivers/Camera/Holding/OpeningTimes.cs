using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Camera.Holding;

/// <summary>
/// Takes the times of one opening, from now on, and tells them once: as its light has settled, or else at its end.
/// </summary>
internal sealed class OpeningTimes(Action<CameraOpening> tell, TimeProvider clock)
{
    private readonly Lock _gate = new();
    private readonly long _began = clock.GetTimestamp();
    private CameraOpening _opening = new(clock.GetUtcNow(), null, null);
    private bool _isTold;

    /// <summary>Notes a picture that is given to whoever holds the camera.</summary>
    public void Take(CameraStill still)
    {
        lock (_gate)
        {
            if (_isTold) return;

            var passed = clock.GetElapsedTime(_began);
            _opening = _opening with { FirstPicture = _opening.FirstPicture ?? passed };
            if (still.IsLightUnsettled) return;

            _opening = _opening with { LightSettled = passed };
        }

        End();
    }

    /// <summary>The opening is over, so its times are told as far as they came, unless they were already.</summary>
    public void End()
    {
        lock (_gate)
        {
            if (_isTold) return;

            _isTold = true;
        }

        tell(_opening);
    }
}
