namespace Nagwag.Packs.Watch.Spotting;

/// <summary>
/// The spotter a program hands the watch, with how much is waited for and shown of its finds. Whoever made the spotter
/// lets it go.
/// </summary>
/// <param name="Spotter">What finds people and animals on a photo.</param>
/// <param name="Limits">How long is waited for it, and how many close-ups go along.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record FittedSpotter(ISpotter Spotter, SpotLimits Limits);
