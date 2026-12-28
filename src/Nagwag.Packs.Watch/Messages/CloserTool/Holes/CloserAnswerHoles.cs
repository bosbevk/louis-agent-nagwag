namespace Nagwag.Packs.Watch.Messages.CloserTool.Holes;

/// <summary>
/// Which place was looked at, what the other model says of how sure it is and of people, and its answer in a frame.
/// </summary>
public sealed record CloserAnswerHoles(string Which, string Judged, string People, string Framed);
