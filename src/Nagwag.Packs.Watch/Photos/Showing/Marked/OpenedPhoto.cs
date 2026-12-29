namespace Nagwag.Packs.Watch.Photos.Showing.Marked;

/// <summary>How a photo came to the person's screen, and what they were told of that has no mark on it.</summary>
/// <param name="How">What became of it and its marks.</param>
/// <param name="IsMarked">Whether the copy with the marks is what opened.</param>
/// <param name="Unmarked">
/// What has no mark, by our own word or the plain name the reader gave it; empty when there is no short way to say it.
/// </param>
/// <param name="WhyNot">Why nothing opened, in the screen's own words; none when something did.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record OpenedPhoto(ShownPhoto How, bool IsMarked = false, string Unmarked = "", string? WhyNot = null)
{
    /// <summary>No photo opened, since none is kept.</summary>
    public static OpenedPhoto None { get; } = new(ShownPhoto.NotShown);
}
