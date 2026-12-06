using Nagwag.Devices.Contract.Camera;

namespace Nagwag.Devices.Emulators.Camera;

/// <summary>
/// A camera with no hardware behind it. It starts straight ahead, turns at once within its reach, and refuses past it.
/// </summary>
/// <remarks>
/// Fowler's fake: a working object that takes a shortcut, here an angle kept in memory instead of a motor. It keeps
/// the same contract as the real camera's driver, so the tool and its tests are proved before any hardware exists,
/// and the same tests later run on the real one.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed class PretendCamera : ICameraPan
{
    /// <inheritdoc />
    public int Degrees { get; private set; }

    /// <inheritdoc />
    public PanLimits Reach { get; } = new(-35, 35);

    /// <inheritdoc />
    public Task PanToAsync(int degrees, CancellationToken cancellationToken)
    {
        // A caller that has already given up gets no turn: the camera stays where it is.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);

        // Past its reach the camera refuses on its own, whatever was checked before it was asked.
        if (!Reach.Allows(degrees))
            return Task.FromException(new ArgumentOutOfRangeException(nameof(degrees), degrees, null));

        Degrees = degrees;
        return Task.CompletedTask;
    }
}
