namespace Nagwag.Devices.Contract.Camera.HeldBack;

/// <summary>
/// The camera works, and is held back from what it was asked for, so as not to get warmer. It is no failure: no part is
/// marked down for it, nothing is tried again because of it, and no rest begins.
/// </summary>
public sealed class CameraHeldBackException : Exception
{
    /// <summary>One for this reason, with the time left when that can be told.</summary>
    private CameraHeldBackException(HeldBackWhy why, TimeSpan? left) => (Why, Left) = (why, left);

    /// <summary>What holds it back.</summary>
    public HeldBackWhy Why { get; }

    /// <summary>
    /// How long until it may be asked again, always more than nothing, or none when nobody can tell.
    /// </summary>
    public TimeSpan? Left { get; }

    /// <summary>That time in whole seconds, rounded up, so whoever waits that long never comes too early.</summary>
    public int? SecondsLeft => Left is { } left ? (int)Math.Ceiling(left.TotalSeconds) : null;

    /// <summary>The refusal of a camera that may not be open now.</summary>
    public static CameraHeldBackException CreateKeptClosed() => new(HeldBackWhy.KeptClosed, left: null);

    /// <summary>The refusal of a photo that was asked for before its time, with how long is left until then.</summary>
    public static CameraHeldBackException CreateTooSoon(TimeSpan left)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(left, TimeSpan.Zero);
        return new CameraHeldBackException(HeldBackWhy.TooSoon, left);
    }
}
