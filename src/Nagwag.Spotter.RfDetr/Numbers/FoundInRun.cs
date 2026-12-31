namespace Nagwag.Spotter.RfDetr.Numbers;

/// <summary>What one run of the model gave.</summary>
/// <param name="Finds">The people and animals it found in the view.</param>
/// <param name="HasOneOutside">
/// Whether it also found one whose box lies wholly outside the view, so with no place we can tell.
/// </param>
internal sealed record FoundInRun(IReadOnlyList<RawFind> Finds, bool HasOneOutside);
