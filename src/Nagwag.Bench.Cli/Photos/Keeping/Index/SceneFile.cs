namespace Nagwag.Bench.Cli.Photos.Keeping.Index;

/// <summary>The files an event's scene stands in, beside its photos. An event may have none of them.</summary>
internal static class SceneFile
{
    /// <summary>The scene as JSON, for a model.</summary>
    public const string Json = "scene.json";

    /// <summary>The scene as a simple drawing, for a model.</summary>
    public const string ForModel = "scene-for-model.svg";

    /// <summary>The scene drawn for the person, over their own place. No model ever gets it.</summary>
    public const string ForPerson = "scene.svg";

    /// <summary>All of them, which go with their event.</summary>
    public static IReadOnlyList<string> All { get; } = [Json, ForModel, ForPerson];
}
