using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Tests.Noticing;

/// <summary>What the pretend Eye does with one ask: this answer, after this long.</summary>
internal sealed record Reply(HeatAnswer Answer, TimeSpan After)
{
    /// <summary>The sensor notices movement, told at once.</summary>
    public static Reply Yes { get; } = new(HeatAnswer.Movement, TimeSpan.Zero);

    /// <summary>The sensor notices nothing, told at once.</summary>
    public static Reply No { get; } = new(HeatAnswer.Still, TimeSpan.Zero);

    /// <summary>The Eye's state lets nobody read, told at once.</summary>
    public static Reply Refused { get; } = new(HeatAnswer.Refused, TimeSpan.Zero);

    /// <summary>No reading comes of the ask, and that is clear at once.</summary>
    public static Reply Nothing { get; } = new(HeatAnswer.Nothing, TimeSpan.Zero);

    /// <summary>A no that would take a minute, far longer than any ask may.</summary>
    public static Reply Held { get; } = new(HeatAnswer.Still, TimeSpan.FromMinutes(1));

    /// <summary>How long the ask goes on once it was given up.</summary>
    public TimeSpan LetsGoAfter { get; init; }

    /// <summary>The same answer, this many seconds late.</summary>
    public Reply Late(double seconds) => this with { After = TimeSpan.FromSeconds(seconds) };
}
