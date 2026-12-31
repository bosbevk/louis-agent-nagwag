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
    /// <summary>The most money the trial of one pair may use, in US dollars.</summary>
    public const decimal MostUsdForPair = 0.05m;

    /// <summary>Each form alone, and all three together.</summary>
    public static TrialPlan EachForm { get; } =
        new("", [AskedForm.Text, AskedForm.Json, AskedForm.Svg, AskedForm.All], MostRequests: 300, MostUsd: 1m);

    /// <summary>Two forms together, a trial for each two and each order.</summary>
    public static IReadOnlyList<TrialPlan> Pairs { get; } =
    [
        .. AskedForm.Pairs.Select(pair =>
            new TrialPlan($"-{pair.Name.Replace('+', '-')}", [pair], MostRequests: 75, MostUsdForPair))
    ];

    /// <summary>Its questions.</summary>
    public IReadOnlyList<SceneAsk> Asks { get; } = SceneAsk.Of(Forms);

    /// <summary>The file this model's answers are kept in.</summary>
    public string FileOf(SceneModel asked) => $"{asked.File}{FileEnd}.jsonl";

    /// <summary>
    /// The trial and the model these words choose, such as "gemma json+svg"; none when they choose no model.
    /// </summary>
    public static (TrialPlan Plan, SceneModel Asked)? Find(IReadOnlyList<string> words)
    {
        var pair = Pairs.FirstOrDefault(plan => plan.Forms[0].Name == words.LastOrDefault());
        var asked = SceneModel.Find(pair is null ? words : [.. words.SkipLast(1)]);
        return asked is null ? null : (pair ?? EachForm, asked);
    }
}
