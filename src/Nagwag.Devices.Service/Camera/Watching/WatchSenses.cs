using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Service.Camera.Watching;

/// <summary>
/// What the Eye's own sampling of its sensors tells a watch: the signs its permission goes by, and the number of the
/// movement its photos belong to.
/// </summary>
public sealed class WatchSenses(WatchLease lease)
{
    private long _visit;

    /// <summary>The number of the newest movement since the start, or none while there was none.</summary>
    public long? Movement => Volatile.Read(ref _visit) is > 0 and var visit ? visit : null;

    /// <summary>
    /// Hears one reading of the sensors, with only the halves that count.
    /// </summary>
    /// <param name="kept">The halves that count.</param>
    /// <param name="heatMovements">How many new movements the heat sensor has counted by then.</param>
    /// <param name="visit">The newest movement's number, 0 before the first.</param>
    public void Read(PresenceReply kept, long heatMovements, long visit)
    {
        // The number first, so no photo that this sign opens the camera for is told as the movement's before it.
        Volatile.Write(ref _visit, visit);
        lease.Read(kept, heatMovements);
    }
}
