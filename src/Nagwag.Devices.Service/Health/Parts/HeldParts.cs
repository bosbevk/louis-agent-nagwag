using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Health.Parts;

/// <summary>
/// The parts held unavailable until the program stops, since their driver never proved itself at the start. A hold is
/// never lifted, so nothing a driver says later can make the part look healthy again.
/// </summary>
internal sealed class HeldParts
{
    private readonly HashSet<DevicePart> _held = [];

    /// <summary>Holds this part, answering whether it wasn't held already.</summary>
    public bool Hold(DevicePart part) => _held.Add(part);

    /// <summary>Whether this part is held.</summary>
    public bool Holds(DevicePart part) => _held.Contains(part);
}
