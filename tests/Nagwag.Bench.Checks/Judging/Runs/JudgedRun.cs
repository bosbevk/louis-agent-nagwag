using System.Text.Json.Serialization;
using LouisAgent.Core.Config.Choices;
using LouisAgent.Core.Pricing.Rates;
using LouisAgent.Core.Usage.Reports;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Judging.Runs.Plays;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Bench.Checks.Judging.Runs;

/// <summary>
/// What the judge made of a kept run's plays, as its own file keeps it: who judged, which run, every mark and what it
/// all cost.
/// </summary>
/// <param name="Name">The conversation that was judged, which its file is named for.</param>
/// <param name="PlayedIn">The name of the file that holds the plays.</param>
/// <param name="Model">The model that judged.</param>
/// <param name="Thinking">How hard it was told to think.</param>
/// <param name="Planned">How many marks there were to be.</param>
/// <param name="StartedAt">When the judging started.</param>
public sealed record JudgedRun(
    string Name,
    string PlayedIn,
    string Model,
    ThinkingEffort Thinking,
    int Planned,
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset StartedAt) : IKeptRun<JudgedRun>
{
    /// <summary>What came of each question it was asked, in order.</summary>
    [JsonRequired]
    public IReadOnlyList<PlayMark> Marks { get; init; } = [];

    /// <summary>Why the judging stopped before the last question; none when it didn't.</summary>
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

    /// <summary>The play's number for each mark that is "not met".</summary>
    public IReadOnlyList<int> NotMet => FindPlays(false);

    /// <summary>The play's number for each question the judge gave no mark to.</summary>
    public IReadOnlyList<int> Unmarked => FindPlays(null);

    /// <summary>
    /// What the judge's marks came to, whatever code found. It passes only when every mark was given and met, and with
    /// one that wasn't given it is unfinished.
    /// </summary>
    public EvalVerdict Verdict => this switch
    {
        // One with nothing asked would otherwise pass with no answer ever looked at.
        { Stopped: not null } or { Marks.Count: 0 } or { Unmarked.Count: > 0 } => EvalVerdict.Unfinished,
        _ when Marks.Count < Planned => EvalVerdict.Unfinished,
        { NotMet.Count: 0 } => EvalVerdict.Passed,
        _ => EvalVerdict.Missed
    };

    /// <summary>The run on these plays, with nothing marked yet, its cost to be shown in this currency.</summary>
    public static JudgedRun Of(KeptPlays plays, DisplayCurrency shownIn, DateTimeOffset startedAt)
    {
        var questions = plays.FindQuestions().Count();
        var run = new JudgedRun(plays.Conversation.Id, Path.GetFileName(plays.File), LiveJudge.Model, LiveJudge.Effort,
            questions, startedAt);
        return run with { ShownIn = shownIn };
    }

    /// <inheritdoc />
    public JudgedRun Stop(string why) => this with { Stopped = KeptRuns.AddReason(Stopped, why) };

    /// <summary>The run with what came of one more question in it.</summary>
    public JudgedRun With(PlayMark mark) => this with { Marks = [.. Marks, mark] };

    /// <summary>The play's number for each question that came to this, none being no mark.</summary>
    private IReadOnlyList<int> FindPlays(bool? met) =>
        [.. Marks.Where(mark => mark.Given.Met == met).Select(mark => mark.Play)];
}
