namespace Nagwag.Bench.Testing.Messages.Holes.Pictures;

/// <summary>
/// How many photos should have opened on the person's screen, how many did, and how often the model tried to show one.
/// </summary>
public sealed record PhotosOpenedHoles(int Wanted, int Opened, int Shown);
