using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Allowing;

namespace Nagwag.Devices.Drivers.Camera;

/// <summary>
/// How the camera stands at one moment, as its port and its heat say: whether it can't be closed, what open camera was
/// lost, what the heat allows, when the heat last closed it while it was open, and whether the watch over its heat has
/// gone round yet.
/// </summary>
internal sealed record CameraStanding(
    bool WontClose, CameraLoss? Lost, HeatAllowance Allowed, long? ClosedForHeatAt, bool HasBeenWatched)
{
    /// <summary>A camera with nothing against it, for whoever asks only what the driver itself holds.</summary>
    public static CameraStanding Clear { get; } =
        new(WontClose: false, Lost: null, HeatAllowance.Everything, ClosedForHeatAt: null, HasBeenWatched: true);

    /// <summary>How this camera stands now, with this heat of its own.</summary>
    public static CameraStanding ReadFrom(ICameraHardware camera, CameraHeat heat) =>
        new(ReadWontClose(camera, heat), camera.Lost, HeatAllowance.ReadFrom(heat), heat.ClosedForHeatAt,
            heat.LastRoundEndedAt is not null);

    /// <summary>
    /// Refuses a still that this camera may not even take for itself: it can't be closed, or its heat allows none, not
    /// its cooling photo either, or holds back its next try.
    /// </summary>
    public void ThrowIfItMayTakeNoStill()
    {
        var allowed = WontClose ? HeatAllowance.NothingWhileItWontClose : Allowed;
        if (!allowed.MayProveItself) throw allowed.Refusal();
    }

    /// <summary>Refuses to open this camera while it can't be closed or its heat keeps it closed.</summary>
    public void ThrowIfItMayNotStayOpen()
    {
        var allowed = WontClose ? HeatAllowance.NothingWhileItWontClose : Allowed;
        if (!allowed.MayStayOpen) throw allowed.Refusal();
    }

    /// <summary>
    /// Whether the camera can't be closed now. The end of a program that wouldn't go is not enough: the camera must be
    /// seen off after it.
    /// </summary>
    private static bool ReadWontClose(ICameraHardware camera, CameraHeat heat)
    {
        bool holdsAChild = camera.HoldsAChild;
        if (holdsAChild) heat.HearOfAHeldProgram();
        return holdsAChild || heat.WontClose;
    }
}
