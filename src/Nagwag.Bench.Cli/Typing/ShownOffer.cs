namespace Nagwag.Bench.Cli.Typing;

/// <summary>An offer of a photo as the person read it, which their typed yes answers.</summary>
/// <param name="Photo">Which kept photo it offers.</param>
/// <param name="At">The time the offer's line gave, in UTC.</param>
internal sealed record ShownOffer(Guid Photo, DateTimeOffset At);
