using Nagwag.Devices.Service.Camera.Pace;

namespace Nagwag.Devices.Service.Tests.Camera.Pace;

/// <summary>
/// The callers' pace of a device whose camera watches no heat, which holds nobody back, for a test about something
/// else.
/// </summary>
internal static class OpenPace
{
    /// <summary>A pace of its own.</summary>
    public static CallersPace Create() => new(camera: null, TimeProvider.System);

    /// <summary>The signs of a movement, read for a pace of their own.</summary>
    public static MovementSigns CreateSigns() => new(Create(), TimeProvider.System);
}
