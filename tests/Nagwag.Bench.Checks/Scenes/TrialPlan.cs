using LouisAgent.Choices;
using LouisAgent.Core.Config.Choices;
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
    /// <summary>The most US dollars the trial of one pair may use, or of one form with another effort.</summary>
    public const decimal MostUsdForPair = 0.05m;

    /// <summary>The most requests of such a trial.</summary>
    private const int MostRequestsForPair = 75;

    /// <summary>Each form alone, and all three together.</summary>
    public static TrialPlan EachForm { get; } =
        new("", [AskedForm.Text, AskedForm.Json, AskedForm.Svg, AskedForm.All], MostRequests: 300, MostUsd: 1m);

    /// <summary>Two forms together, a trial for each two and each order.</summary>
    public static IReadOnlyList<TrialPlan> Pairs { get; } =
    [
        .. AskedForm.Pairs.Select(pair =>
            new TrialPlan($"-{pair.Name.Replace('+', '-')}", [pair], MostRequestsForPair, MostUsdForPair))
    ];

    /// <summary>How much the model thinks first in this trial alone; none leaves it at the model's usual.</summary>
    public ThinkingEffort? Effort { get; private init; }

    /// <summary>Its questions.</summary>
    public IReadOnlyList<SceneAsk> Asks { get; } = SceneAsk.Of(Forms);

    /// <summary>The file this model's answers are kept in.</summary>
    public string FileOf(SceneModel asked) => $"{asked.File}{FileEnd}.jsonl";

    /// <summary>
    /// The trial and the model these words choose, such as "gemma json+svg" or "json off"; none when they choose none.
    /// </summary>
    public static (TrialPlan Plan, SceneModel Asked)? Find(IReadOnlyList<string> words)
    {
        if (words is [.., var form, var effort] && SettingChoice.TryParse(effort, out ThinkingEffort? other))
            return FindOtherEffort(SceneModel.Find([.. words.SkipLast(2)]), form, other!.Value);

        var pair = Pairs.FirstOrDefault(plan => plan.Forms[0].Name == words.LastOrDefault());
        var asked = SceneModel.Find(pair is null ? words : [.. words.SkipLast(1)]);
        return asked is null ? null : (pair ?? EachForm, asked);
    }

    /// <summary>
    /// One form alone with another effort than this model's usual one. With the usual one there is none, since those
    /// questions have their answers in the trial of each form.
    /// </summary>
    private static (TrialPlan Plan, SceneModel Asked)? FindOtherEffort(SceneModel? asked, string form,
        ThinkingEffort effort)
    {
        if (asked is null || asked.Effort == effort) return null;
        if (AskedForm.Alone.FirstOrDefault(one => one.Name == form) is not { } alone) return null;

        var plan = new TrialPlan($"-{form}-{effort.Wire()}", [alone], MostRequestsForPair, MostUsdForPair)
        {
            Effort = effort
        };
        return (plan, asked);
    }
}
