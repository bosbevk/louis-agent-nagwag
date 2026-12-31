namespace Nagwag.Packs.Watch.Spotting.Answers;

/// <summary>
/// What came of one look. It carries its photo's number and time, so a late answer can't land on another photo.
/// </summary>
public abstract record SpotterAnswer(long Number, DateTimeOffset? TakenAt);
