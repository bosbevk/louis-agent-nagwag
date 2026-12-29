namespace Nagwag.Packs.Watch.Reading.Story.Asking;

/// <summary>One picture of what goes on, and when it was taken.</summary>
/// <param name="Picture">The picture.</param>
/// <param name="Time">When it was taken, in words, as the person reads times.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record StoryPicture(PictureToRead Picture, string Time);
