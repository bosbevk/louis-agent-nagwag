using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Failures;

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
}
