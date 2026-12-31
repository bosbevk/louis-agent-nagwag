using Nagwag.Bench.Cli.Photos.Recording.Evidence;
using Nagwag.Packs.Watch.Movements.Recording;

namespace Nagwag.Bench.Cli.Photos.Recording;

/// <summary>Available evidence for one reading or line about a still.</summary>
/// <param name="Stage">Which kind of reading or line this is.</param>
/// <param name="Explanation">The available reading or words told to the person.</param>
/// <param name="PeopleCount">The reading's count when available.</param>
/// <param name="MarksExpected">Whether there were boxes to draw.</param>
/// <param name="Marked">The relative path of the marked JPEG when produced.</param>
internal sealed record WatchTestReading(WatchPhotoStage Stage, string? Explanation, int? PeopleCount,
    bool MarksExpected, string? Marked)
{
    /// <summary>The earlier input for an action reading, whose newest photo is the enclosing frame.</summary>
    public WatchTestCollage? Action { get; init; }

    /// <summary>What the program made of who is there; none where no person finder looks.</summary>
    public WatchTestVerdict? Verdict { get; init; }
}
