using LouisAgent.Choices;
using Nagwag.Bench.Checks.Scenes.Written;

namespace Nagwag.Bench.Checks.Scenes.Asking;

/// <summary>One question to the model: which scene, in which form, and in which round.</summary>
/// <param name="Scene">The scene's name.</param>
/// <param name="IsSwapped">Whether its sure ones are maybes and its maybes sure.</param>
/// <param name="Form">How it is written.</param>
/// <param name="Round">The round, from 1.</param>
public sealed record SceneAsk(string Scene, bool IsSwapped, AskedForm Form, int Round)
{
    /// <summary>How often each is asked.</summary>
    public const int Rounds = 3;

    /// <summary>
    /// Every question in these forms, a whole round first, so a run that stops early still has each scene.
    /// </summary>
    public static IReadOnlyList<SceneAsk> Of(IReadOnlyList<AskedForm> forms) =>
    [
        .. from round in Enumerable.Range(1, Rounds)
        from scene in WrittenScenes.All
        from isSwapped in new[] { false, true }
        from form in forms
        select new SceneAsk(scene.Name, isSwapped, form, round)
    ];

    /// <summary>What the scene is called with its certainty, such as "cat, swapped".</summary>
    public string Title => IsSwapped ? $"{Scene}, swapped" : Scene;

    /// <summary>What the question is known by in the kept file, such as "cat.swapped.json.2".</summary>
    public string Key => $"{Scene}.{(IsSwapped ? "swapped" : "written")}.{Form.Wire()}.{Round}";
}
