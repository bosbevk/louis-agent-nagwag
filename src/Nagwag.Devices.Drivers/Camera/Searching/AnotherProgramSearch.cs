using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Power;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Camera.Searching;

/// <summary>
/// Looks for somebody else's program at the camera, before a trial and in each round of the watch over its power, and
/// passes on what it found. It ends no program, whoever started it.
/// </summary>
internal sealed class AnotherProgramSearch(
    ICameraHardware hardware,
    CameraHeat heat,
    CameraModuleState state,
    CameraNotes notes)
{
    /// <summary>Looks once, begun now, and gives why nothing may be started, or none.</summary>
    public CaptureFailedException? Look()
    {
        if (TryLook(heat.BeginLook(), out var found)) notes.WriteLook(found);
        return found;
    }

    /// <summary>
    /// Takes one round, begun before the camera's power was read, and tells what came of it. One that breaks leaves
    /// nobody knowing how the camera is.
    /// </summary>
    public void TakeRound(CameraLook look, CameraPowerStatus power)
    {
        bool hasLooked;
        CaptureFailedException? found;
        try
        {
            hasLooked = TryDecide(look, power, out found);
        }
        catch (Exception broke)
        {
            heat.TakeLook(look, CameraPowerStatus.NotKnown, holdsAChild: false);
            notes.WriteBrokenRound(broke);
            return;
        }

        // Told only once all is decided, so whoever reads it finds the camera as the note says.
        notes.WriteRound(hasLooked, found);
    }

    /// <summary>Tells the heat of a program that couldn't be ended, so the camera must be seen off after it.</summary>
    public void HearIfItCantClose(CaptureFailedException? failed)
    {
        if (failed?.Reason is PartReason.CannotClose) heat.HearOfAHeldProgram();
    }

    /// <summary>
    /// Keeps what a round shows of the camera, and answers whether anybody had to be looked for. Only a camera that is
    /// on with no program of ours there is worth that look.
    /// </summary>
    private bool TryDecide(CameraLook look, CameraPowerStatus power, out CaptureFailedException? found)
    {
        found = null;
        bool holdsAChild = hardware.HoldsAChild;
        bool hasLooked = power is CameraPowerStatus.On && !holdsAChild && TryLook(look, out found);
        heat.TakeLook(look, power, holdsAChild, found is { IsSomebodyElses: true });
        return hasLooked;
    }

    /// <summary>Looks once in a look that began before and keeps what it found, unless it counts for nothing.</summary>
    private bool TryLook(CameraLook look, out CaptureFailedException? found)
    {
        // The camera's own programs are on the same list, so a look counts only when none of them was there meanwhile.
        found = null;
        if (!heat.HasBeenIdleSince(look)) return false;
        var seen = hardware.FindAnotherProgram();
        if (!heat.HasBeenIdleSince(look)) return false;

        found = seen;
        state.KeepLook(found);
        HearIfItCantClose(found);
        return true;
    }
}
