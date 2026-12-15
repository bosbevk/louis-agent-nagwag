using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.InfraredLights.Time;

namespace Nagwag.Devices.Drivers.InfraredLights.Protection;

/// <summary>
/// Keeps the exposure record, lit or dark: an exposure is saved at its first reading above the LED's rating and at its
/// end. A save that fails holds the lights off, and is tried again each pass until it holds, never as a lockout.
/// </summary>
internal sealed class ExposureWatch(ILightsHardware hardware, ProtectionState state)
{
    private ExposureRecord? _going;
    private RunningTime _lastAbove;
    private ExposureRecord? _owed;

    /// <summary>Looks at one reading, under the driver's turn, and keeps the record it adds to.</summary>
    public void Inspect(LightsReading reading, RunningTime now, List<ProtectionNote> notes)
    {
        if (state.History is not { } history)
            return;

        if (reading.BoardCelsius.IsAbove(hardware.Limits.LedRatingCelsius))
        {
            Above(history, reading.BoardCelsius.Value, now, notes);
            return;
        }

        // The exposure's end is saved with all it came to.
        if (_going is { } ended)
            _owed = ended;
        _going = null;
        SaveOwed(history);
    }

    /// <summary>A reading above the rating: the exposure begun and saved at once, or carried on in memory.</summary>
    private void Above(ProtectionHistory history, double celsius, RunningTime now, List<ProtectionNote> notes)
    {
        if (_going is { } going)
        {
            _going = going.Continued(celsius, now.Total - _lastAbove.Total);
        }
        else
        {
            _going = (_owed ?? history.Exposure).Begun(celsius);
            _owed = _going;
            notes.Add(new ProtectionNote(ProtectionCause.Exposure));
        }

        _lastAbove = now;
        SaveOwed(history);
    }

    /// <summary>Saves the record owed, if one is, and holds the lights off until it is kept.</summary>
    private void SaveOwed(ProtectionHistory history)
    {
        if (_owed is { } owed && state.TrySaveDiagnostic(history with { Exposure = owed }))
            _owed = null;
        state.HoldForExposure(_owed is not null);
    }
}
