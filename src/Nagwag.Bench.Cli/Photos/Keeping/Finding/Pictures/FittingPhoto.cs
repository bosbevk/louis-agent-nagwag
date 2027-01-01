using Nagwag.Bench.Cli.Photos.Keeping.Index;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding.Pictures;

/// <summary>A kept photo that fits what is looked for, before its file is read.</summary>
/// <param name="Place">Its event.</param>
/// <param name="Number">Its number there, from 1.</param>
/// <param name="At">When it was taken, as the person's clock had it.</param>
/// <param name="Kept">What the index says of it.</param>
/// <param name="Words">What was read on it that fits.</param>
internal sealed record FittingPhoto(EventPlace Place, int Number, DateTime At, KeptPhoto Kept, string Words)
{
    /// <summary>Whether it fits by a vehicle or an animal, which looks the same on the photos around it.</summary>
    public bool IsOfAThing { get; init; }
}
