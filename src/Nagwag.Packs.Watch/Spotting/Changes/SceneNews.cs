namespace Nagwag.Packs.Watch.Spotting.Changes;

/// <summary>What one answer of the spotter comes to.</summary>
/// <param name="Changes">What changed, a line for each. None says that nothing did, never that nobody is there.</param>
/// <param name="InView">
/// Everybody it counts as in view, also those who sit still and those it isn't sure of yet. A look that failed leaves
/// them as they were. None says only that no box was found.
/// </param>
public sealed record SceneNews(IReadOnlyList<SceneChange> Changes, IReadOnlyList<SeenThing> InView);
