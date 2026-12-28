using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Packs.Watch.Tests.Noticing;

/// <summary>
/// A clock a test moves, whose time of day can also jump, as a computer's does when it is set right, and that can
/// break.
/// </summary>
internal sealed class ListeningClock(DateTimeOffset start) : FakeTimeProvider(start)
{
    private TimeSpan _jumped;

    /// <summary>Whether whoever asks it for the steady time gets an error, which no clock should ever give.</summary>
    public bool IsBroken { get; set; }

    /// <summary>Moves the time of day alone, with no time passing.</summary>
    public void Jump(TimeSpan by) => _jumped += by;

    /// <summary>The time of day, with every jump so far.</summary>
    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _jumped;

    /// <summary>
    /// The steady time, which no jump touches; the fake would otherwise read it from the time of day.
    /// </summary>
    public override long GetTimestamp() =>
        IsBroken ? throw new InvalidOperationException() : base.GetUtcNow().UtcTicks;
}
