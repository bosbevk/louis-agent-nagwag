namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;

/// <summary>
/// What the holders of a part's nodes mean for a bench case, and why: who holds what, or what couldn't be read.
/// </summary>
public sealed record HolderVerdict(HolderVerdict.Answer Outcome, string Because)
{
    /// <summary>Nobody stands in the way.</summary>
    public static HolderVerdict Proceed { get; } = new(Answer.Proceed, "");

    /// <summary>The three things the holders can mean.</summary>
    public enum Answer
    {
        /// <summary>Nobody is known to hold a node, and nothing that matters went unread.</summary>
        Proceed,

        /// <summary>Another process holds a node, or may do so without our seeing it.</summary>
        HeldByAnother,

        /// <summary>The case is over, and the runner or a process it started still holds a node.</summary>
        LeftBehind
    }
}
