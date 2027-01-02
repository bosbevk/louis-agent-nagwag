using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Bench.Cli.Photos.Keeping.Passing;

/// <summary>One stretch of an event in which somebody was in view.</summary>
/// <param name="From">When they were first found, in UTC.</param>
/// <param name="Until">When they were last found, in UTC.</param>
/// <param name="First">Where across the picture that was at first.</param>
/// <param name="Last">And at last.</param>
/// <param name="Way">Which way they went.</param>
/// <param name="MostAtOnce">The most people on one photo of it, without those who were only faintly found.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record Pass(
    DateTimeOffset From,
    DateTimeOffset Until,
    StorySpot First,
    StorySpot Last,
    PassWay Way,
    int MostAtOnce);
