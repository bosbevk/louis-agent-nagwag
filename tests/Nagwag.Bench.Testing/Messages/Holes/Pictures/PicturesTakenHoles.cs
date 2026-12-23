namespace Nagwag.Bench.Testing.Messages.Holes.Pictures;

/// <summary>How many pictures there were when the first call was asked, and how many in the whole turn.</summary>
public sealed record PicturesTakenHoles(int Before, int Pictures);
