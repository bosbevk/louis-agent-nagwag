using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Recording;

/// <summary>
/// The collage used in a watch request, none when the photos went one by one, its prior stills in their order, and any
/// reading failure.
/// </summary>
public sealed record WatchActionRead(ReadOnlyMemory<byte>? Collage, IReadOnlyList<WatchActionFrame> Prior,
    ReadingFailure? Failure)
{
    /// <summary>All that was answered, each step too; none when the photos didn't show it clearly.</summary>
    public DoingReading? Answer { get; init; }

    /// <summary>
    /// What that answer says of people in all these photos together. Without an answer it can't tell, and that is never
    /// that nobody is there.
    /// </summary>
    public ModelSaid Said => Answer is { } answer ? ModelOpinion.Of(answer).Said : ModelSaid.CannotTell;
}
