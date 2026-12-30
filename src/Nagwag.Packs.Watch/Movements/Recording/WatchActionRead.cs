using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Movements.Recording;

/// <summary>The collage used in a watch request, its prior stills in tile order, and any reading failure.</summary>
public sealed record WatchActionRead(ReadOnlyMemory<byte> Collage, IReadOnlyList<WatchActionFrame> Prior,
    ReadingFailure? Failure);
