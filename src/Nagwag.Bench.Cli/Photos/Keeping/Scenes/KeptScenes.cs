namespace Nagwag.Bench.Cli.Photos.Keeping.Scenes;

/// <summary>All that <c>scene.json</c> holds: the scene after each look of the event, the oldest first.</summary>
internal sealed record KeptScenes(IReadOnlyList<KeptScene> Scenes);
