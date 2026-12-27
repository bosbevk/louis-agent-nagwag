using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Allowing;

namespace Nagwag.Devices.Drivers.Camera;

/// <summary>
/// How the camera stands at one moment, as its port and its heat say: whether it can't be closed, what open camera was
/// lost, what the heat allows, and when the heat last closed it while it was open.
/// </summary>
internal sealed record CameraStanding(bool WontClose, CameraLoss? Lost, HeatAllowance Allowed, long? ClosedForHeatAt)
{
    /// <summary>A camera with nothing against it, for whoever asks only what the driver itself holds.</summary>
    public static CameraStanding Clear { get; } =
        new(WontClose: false, Lost: null, HeatAllowance.Everything, ClosedForHeatAt: null);

    /// <summary>How this camera stands now, with this heat of its own.</summary>
    public static CameraStanding ReadFrom(ICameraHardware camera, CameraHeat heat) =>
        new(ReadWontClose(camera, heat), camera.Lost, ReadAllowed(camera, heat), heat.ClosedForHeatAt);

    /// <summary>
    /// What the heat allows now. Only a camera that can stay open obeys it yet: nobody reads the Pi's chip for one of
    /// single stills, so by the rule its warmth would count as unread for good.
    /// </summary>
    private static HeatAllowance ReadAllowed(ICameraHardware camera, CameraHeat heat) =>
        camera.CanStayOpen ? HeatAllowance.ForStage(heat.JudgeNow()) : HeatAllowance.Everything;

    /// <summary>
    /// Whether the camera can't be closed now. One that can stay open must be seen off after that, which nobody can do
    /// for one of single stills yet, so there its program's end is enough.
    /// </summary>
    private static bool ReadWontClose(ICameraHardware camera, CameraHeat heat)
    {
        bool holdsAChild = camera.HoldsAChild;
        if (holdsAChild) heat.HearOfAHeldProgram();
        return holdsAChild || (camera.CanStayOpen && heat.WontClose);
    }
}
