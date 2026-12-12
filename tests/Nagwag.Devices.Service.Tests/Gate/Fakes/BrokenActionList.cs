using System.Collections;
using Nagwag.Devices.Service.Gate.Actions;

namespace Nagwag.Devices.Service.Tests.Gate.Fakes;

/// <summary>
/// A list of actions that fails with this whenever it is asked anything, so the gate's own deciding fails partway.
/// </summary>
internal sealed class BrokenActionList(Exception failure) : IReadOnlySet<DeviceAction>
{
    /// <inheritdoc />
    public int Count => throw failure;

    /// <inheritdoc />
    public bool Contains(DeviceAction item) => throw failure;

    /// <inheritdoc />
    public bool IsProperSubsetOf(IEnumerable<DeviceAction> other) => throw failure;

    /// <inheritdoc />
    public bool IsProperSupersetOf(IEnumerable<DeviceAction> other) => throw failure;

    /// <inheritdoc />
    public bool IsSubsetOf(IEnumerable<DeviceAction> other) => throw failure;

    /// <inheritdoc />
    public bool IsSupersetOf(IEnumerable<DeviceAction> other) => throw failure;

    /// <inheritdoc />
    public bool Overlaps(IEnumerable<DeviceAction> other) => throw failure;

    /// <inheritdoc />
    public bool SetEquals(IEnumerable<DeviceAction> other) => throw failure;

    /// <inheritdoc />
    public IEnumerator<DeviceAction> GetEnumerator() => throw failure;

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
