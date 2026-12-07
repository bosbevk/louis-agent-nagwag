using System.Collections;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Devices.Service.Tests.Gate.Fakes;

/// <summary>
/// A list of tools that fails with this whenever it is asked anything, so the gate's own deciding fails partway.
/// </summary>
internal sealed class BrokenToolList(Exception failure) : IReadOnlySet<DeviceTool>
{
    /// <inheritdoc />
    public int Count => throw failure;

    /// <inheritdoc />
    public bool Contains(DeviceTool item) => throw failure;

    /// <inheritdoc />
    public bool IsProperSubsetOf(IEnumerable<DeviceTool> other) => throw failure;

    /// <inheritdoc />
    public bool IsProperSupersetOf(IEnumerable<DeviceTool> other) => throw failure;

    /// <inheritdoc />
    public bool IsSubsetOf(IEnumerable<DeviceTool> other) => throw failure;

    /// <inheritdoc />
    public bool IsSupersetOf(IEnumerable<DeviceTool> other) => throw failure;

    /// <inheritdoc />
    public bool Overlaps(IEnumerable<DeviceTool> other) => throw failure;

    /// <inheritdoc />
    public bool SetEquals(IEnumerable<DeviceTool> other) => throw failure;

    /// <inheritdoc />
    public IEnumerator<DeviceTool> GetEnumerator() => throw failure;

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
