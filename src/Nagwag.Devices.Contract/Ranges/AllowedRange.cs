namespace Nagwag.Devices.Contract.Ranges;

/// <summary>
/// The values a setting may take, from the least to the most, both ends among them. Ask it whether a value is one
/// before the value is used.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record AllowedRange<T>(T Least, T Most)
    where T : IComparable<T>
{
    /// <summary>Whether the range holds one value only.</summary>
    public bool IsOneValue => Least.CompareTo(Most) == 0;

    /// <summary>Whether the value lies in the range. A number that isn't one never does.</summary>
    // .NET orders such a number below every other, so it fails the first comparison.
    public bool Allows(T value) => value.CompareTo(Least) >= 0 && value.CompareTo(Most) <= 0;
}
