namespace Nagwag.Devices.Emulators.Tests.Camera;

/// <summary>A clock that always says the same moment, so a picture's time can be checked exactly.</summary>
internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    /// <summary>The one moment this clock knows.</summary>
    public override DateTimeOffset GetUtcNow() => now;
}
