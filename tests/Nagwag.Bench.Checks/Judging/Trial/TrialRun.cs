using System.Text.Json.Serialization;
using LouisAgent.Core.Config.Choices;
using LouisAgent.Core.Pricing.Rates;
using LouisAgent.Core.Usage.Reports;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Bench.Checks.Judging.Trial;

/// <summary>A trial of the judge, as its file keeps it: who judged, every mark it gave and what it all cost.</summary>
/// <param name="Name">What its file is named for.</param>
/// <param name="Model">The model that judged.</param>
/// <param name="Thinking">How hard it was told to think.</param>
/// <param name="Planned">How many answers it was to mark.</param>
/// <param name="StartedAt">When the trial started.</param>
public sealed record TrialRun(
    string Name,
    string Model,
    ThinkingEffort Thinking,
    int Planned,
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset StartedAt) : IKeptRun<TrialRun>
{
    /// <summary>What came of each answer it was asked about, in order. A person counts them from 1.</summary>
    [JsonRequired]
    public IReadOnlyList<TrialMark> Marks { get; init; } = [];

    /// <summary>Why the trial stopped before the last answer; none when it didn't.</summary>
    [JsonRequired]
    public string? Stopped { get; init; }

    /// <summary>The tokens and the cost in US dollars. A cost of none is an unknown one, never nothing.</summary>
    [JsonRequired]
    public UsageTotal? Usage { get; init; }

    /// <inheritdoc />
    [JsonRequired]
    public int FailedRequests { get; init; }

    /// <inheritdoc />
    [JsonRequired]
    public DisplayCurrency? ShownIn { get; init; }

    /// <summary>The numbers of the answers it marked wrong.</summary>
    public IReadOnlyList<int> Wrong => FindNumbers(mark => mark.IsWrong());

    /// <summary>The numbers of the answers it was asked about and gave no mark.</summary>
    public IReadOnlyList<int> Unmarked => FindNumbers(mark => mark.Given.Met is null);

    /// <summary>
    /// What the trial came to. It passes only when every answer got the mark it should, and with one that got none it
    /// is unfinished, whatever the others got.
    /// </summary>
    public EvalVerdict Verdict => this switch
    {
        // One with no answers at all would otherwise pass with the judge never tried.
        { Stopped: not null } or { Marks.Count: 0 } or { Unmarked.Count: > 0 } => EvalVerdict.Unfinished,
        _ when Marks.Count < Planned => EvalVerdict.Unfinished,
        { Wrong.Count: 0 } => EvalVerdict.Passed,
        _ => EvalVerdict.Missed
    };

    /// <summary>The trial that was asked for, with nothing marked yet, its cost to be shown in this currency.</summary>
    public static TrialRun Of(AskedJudging asked, DisplayCurrency shownIn, DateTimeOffset startedAt) =>
        new(asked.Name, LiveJudge.Model, LiveJudge.Effort, asked.Examples.Count, startedAt) { ShownIn = shownIn };

    /// <inheritdoc />
    public TrialRun Stop(string why) => this with { Stopped = Stopped is null ? why : $"{Stopped}\n{why}" };

    /// <summary>The run with what came of one more answer in it.</summary>
    public TrialRun With(TrialMark mark) => this with { Marks = [.. Marks, mark] };

    /// <summary>The numbers of the answers whose mark is like this, counted from 1.</summary>
    private IReadOnlyList<int> FindNumbers(Func<TrialMark, bool> isLikeThis) =>
        [.. Marks.Index().Where(one => isLikeThis(one.Item)).Select(one => one.Index + 1)];
}
