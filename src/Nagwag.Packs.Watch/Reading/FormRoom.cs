namespace Nagwag.Packs.Watch.Reading;

/// <summary>How many lines each list of the form has room for, and how many letters each line.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record FormRoom(int Lines, int Letters);
