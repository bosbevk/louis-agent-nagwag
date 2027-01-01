namespace Nagwag.Packs.Watch.Photos.Showing.Pages;

/// <summary>One of several photos that a person sees together.</summary>
/// <param name="Photo">The photo.</param>
/// <param name="Title">What stands above it, in our own words: its day, its time and its event.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PagePhoto(EyePhoto Photo, string Title)
{
    /// <summary>The copy with its marks, which the person sees in its place; none when it has none.</summary>
    public ReadOnlyMemory<byte>? Marked { get; init; }
}
