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
    public CaptureFailedException? Look() => Look(heat.BeginLook());

    /// <summary>
    /// Takes one round, begun before the camera's power was read. Only a camera that is on with no program of ours
    /// there is worth a look at who has it.
    /// </summary>
    public void TakeRound(CameraLook look, CameraPowerStatus power)
    {
        bool holdsAChild = hardware.HoldsAChild;
        var found = power is CameraPowerStatus.On && !holdsAChild ? Look(look) : null;
        heat.TakeLook(look, power, holdsAChild, found is { IsSomebodyElses: true });
    }

    /// <summary>Tells the heat of a program that couldn't be ended, so the camera must be seen off after it.</summary>
    public void HearIfItCantClose(CaptureFailedException? failed)
    {
        if (failed?.Reason is PartReason.CannotClose) heat.HearOfAHeldProgram();
    }

    /// <summary>Looks once in a look that began before, keeps what it found and gives it.</summary>
    private CaptureFailedException? Look(CameraLook look)
    {
        // The camera's own programs are on the same list, so a look counts only when none of them was there meanwhile.
        if (!heat.HasBeenIdleSince(look)) return null;
        var found = hardware.FindAnotherProgram();
        if (!heat.HasBeenIdleSince(look)) return null;

        state.KeepLook(found);
        HearIfItCantClose(found);
        notes.WriteLook(found);
        return found;
    }
}
