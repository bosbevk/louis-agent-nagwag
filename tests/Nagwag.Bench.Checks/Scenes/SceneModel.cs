using LouisAgent.Core.Config.Choices;

namespace Nagwag.Bench.Checks.Scenes;

/// <summary>A model the trial can ask. Each has a trial of its own, and all get the same questions.</summary>
/// <param name="Name">What it is called.</param>
/// <param name="Profile">The profile of the command line's settings that asks it.</param>
/// <param name="File">What the names of its trials' files begin with.</param>
/// <param name="Effort">How much it usually thinks first.</param>
public sealed record SceneModel(string Name, string Profile, string File, ThinkingEffort Effort)
{
    /// <summary>Haiku, which costs money and thinks a little.</summary>
    public static SceneModel Haiku { get; } =
        new("claude-haiku-5-5", "anthropic", "trial", ThinkingEffort.Low);

    /// <summary>
    /// The Gemma on this computer, which costs nothing. She doesn't think first, as when she is the Manager agent.
    /// </summary>
    public static SceneModel Gemma { get; } = new("gemma-4-e4b", "gemma", "trial-gemma", ThinkingEffort.Off)
    {
        IsLocal = true
    };

    /// <summary>Whether it may be asked on this computer alone.</summary>
    public bool IsLocal { get; private init; }

    /// <summary>The model these words choose: Haiku without any, and none when they name no model.</summary>
    public static SceneModel? Find(IReadOnlyList<string> words) => words switch
    {
        [] or ["haiku"] => Haiku,
        ["gemma"] => Gemma,
        _ => null
    };
}
