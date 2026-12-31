using LouisAgent.Choices;
using Nagwag.Bench.Checks.Scenes.Asking;

namespace Nagwag.Bench.Checks.Scenes;

/// <summary>
/// Which questions a trial asks and what it may use, over every start. Each has files of its own, so one trial never
/// asks another's questions again.
/// </summary>
/// <param name="FileEnd">What its files' names end in.</param>
/// <param name="Forms">The forms it asks in.</param>
/// <param name="MostRequests">The most requests.</param>
/// <param name="MostUsd">The most money, in US dollars.</param>
public sealed record TrialPlan(string FileEnd, IReadOnlyList<AskedForm> Forms, int MostRequests, decimal MostUsd)
{
    /// <summary>Each form alone, and all three together.</summary>
    public static TrialPlan EachForm { get; } =
        new("", [AskedForm.Text, AskedForm.Json, AskedForm.Svg, AskedForm.All], MostRequests: 300, MostUsd: 1m);

    /// <summary>The pair the Manager agent gets: the text and the drawing.</summary>
    public static TrialPlan Pair { get; } =
        new("-text-svg", [AskedForm.TextAndSvg], MostRequests: 75, MostUsd: 0.05m);

    /// <summary>Its questions.</summary>
    public IReadOnlyList<SceneAsk> Asks { get; } = SceneAsk.Of(Forms);

    /// <summary>The file this model's answers are kept in.</summary>
    public string FileOf(SceneModel asked) => $"{asked.File}{FileEnd}.jsonl";

    /// <summary>
    /// The trial and the model these words choose, such as "gemma text+svg"; none when they choose no model.
    /// </summary>
    public static (TrialPlan Plan, SceneModel Asked)? Find(IReadOnlyList<string> words)
    {
        var isPair = words.Count > 0 && words[^1] == AskedForm.TextAndSvg.Wire();
        var asked = SceneModel.Find(isPair ? [.. words.SkipLast(1)] : words);
        return asked is null ? null : (isPair ? Pair : EachForm, asked);
    }
}
