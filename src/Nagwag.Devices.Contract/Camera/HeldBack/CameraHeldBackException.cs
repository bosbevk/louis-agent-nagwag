namespace Nagwag.Devices.Contract.Camera.HeldBack;

/// <summary>
/// The camera works, and is held back from what it was asked for, so as not to get warmer. It is no failure: no part is
/// marked down for it, nothing is tried again because of it, and no rest begins.
/// </summary>
public sealed class CameraHeldBackException(HeldBackWhy why) : Exception
{
    /// <summary>What holds it back.</summary>
    public HeldBackWhy Why { get; } = why;
}
