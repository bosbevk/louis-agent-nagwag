namespace Nagwag.Devices.Contract.Camera.Pictures;

/// <summary>
/// How near a camera's lens may be asked to focus, in dioptres, from 0, which is far away. Ask it whether a distance
/// is allowed before the lens is sent there.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record LensReach
{
    /// <summary>A reach to its nearest distance. One that isn't a finite number above 0 is refused.</summary>
    public LensReach(double nearestDioptres)
    {
        if (!double.IsFinite(nearestDioptres) || nearestDioptres <= 0)
            throw new ArgumentOutOfRangeException(nameof(NearestDioptres));

        NearestDioptres = nearestDioptres;
    }

    /// <summary>The nearest the lens may be sent, in dioptres.</summary>
    public double NearestDioptres { get; }

    /// <summary>
    /// Whether the lens may be sent to this distance, both ends allowed. One that isn't a finite number never is.
    /// </summary>
    public bool Allows(double lensDioptres) => lensDioptres >= 0 && lensDioptres <= NearestDioptres;
}
