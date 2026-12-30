namespace Nagwag.Packs.Watch.Reading.Doing.Asking;

/// <summary>One small photo of a question, as the model is told of it.</summary>
/// <param name="Number">Its number, the one its bar in the collage shows.</param>
/// <param name="Time">When it was taken, in words, as the person reads times.</param>
/// <param name="IsWhole">Whether it shows all the camera saw, and not the part round whoever is there.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record DoingPhoto(long Number, string Time, bool IsWhole);
