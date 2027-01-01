namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Timing;

/// <summary>
/// How many milliseconds after the sensor each step before a visit's first line was done, or that it wasn't.
/// </summary>
/// <param name="SensorAtUtc">When the sensor noticed something, in UTC as ISO 8601.</param>
/// <param name="Line">The line itself.</param>
/// <param name="Asked">The photo was asked for, which is before the sensor when the camera was open already.</param>
/// <param name="Here">The photo was here.</param>
/// <param name="Finder">The person finder was done.</param>
/// <param name="Count">The count was there.</param>
/// <param name="Story">The description was there.</param>
/// <param name="Hands">The question about the hands was answered.</param>
public sealed record FirstLineHoles(string SensorAtUtc, string Line, string Asked, string Here, string Finder,
    string Count, string Story, string Hands);
