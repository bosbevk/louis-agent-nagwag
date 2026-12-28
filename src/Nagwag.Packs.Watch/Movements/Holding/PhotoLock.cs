using Nagwag.Devices.Contract.Health;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Packs.Watch.Movements.Holding;

/// <summary>
/// Looks at the Eye right before each photo that nobody asked for. Only the Eye the chat opened with may take one, and
/// only while it says itself that its camera is a pretend one.
/// </summary>
/// <param name="opening">The read of the Eye's health the chat opened with.</param>
/// <param name="readHealth">Reads the Eye's health now.</param>
internal sealed class PhotoLock(HealthRead opening, Func<Task<HealthRead>> readHealth)
{
    /// <summary>Why the camera may not be asked now, or none when it may. It gives up when it is told to.</summary>
    public async Task<PhotoHold?> FindHoldAsync(CancellationToken ending)
    {
        // Two unread healths tell nothing of whether it is one Eye, so nothing is asked of whatever answers now.
        if (opening.Health is null) return PhotoHold.OpeningUnread;

        var now = await readHealth().WaitAsync(ending);
        if (now.Health is not { } health) return PhotoHold.HealthUnread;
        if (!now.IsSameEyeAs(opening)) return PhotoHold.AnotherEye;

        return health.PretendParts.Contains(DevicePart.CameraModule) ? null : PhotoHold.RealCamera;
    }
}
