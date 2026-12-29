namespace Nagwag.Packs.Watch.Spotting.Answers;

/// <summary>
/// The spotter couldn't look, and why, which is never read as nobody there. The cause is for the log, never for the
/// chat or a model.
/// </summary>
public sealed record NotSpotted(long Number, DateTimeOffset? TakenAt, SpotterFailure Why, Exception? Cause)
    : SpotterAnswer(Number, TakenAt);
