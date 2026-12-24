namespace Nagwag.Packs.Watch.Noticing;

/// <summary>How often the Eye is asked, how long an answer may take, and what a silence comes to.</summary>
/// <param name="Every">The time from one ask to the next.</param>
/// <param name="Patience">How long one ask may take before it is given up.</param>
/// <param name="Silence">How long nothing may be heard before that is told, and how long an answer counts.</param>
/// <param name="Gap">The longest stretch between two readings that isn't worth telling.</param>
internal sealed record ListeningLimits(TimeSpan Every, TimeSpan Patience, TimeSpan Silence, TimeSpan Gap)
{
    /// <summary>
    /// The limits a program runs with. The sensor says yes for about 2.4 seconds to one movement, so an ask each second
    /// meets it at least twice.
    /// </summary>
    public static ListeningLimits Default { get; } = new(
        Every: TimeSpan.FromSeconds(1),
        Patience: TimeSpan.FromSeconds(2),
        Silence: TimeSpan.FromSeconds(5),
        Gap: TimeSpan.FromSeconds(2));
}
