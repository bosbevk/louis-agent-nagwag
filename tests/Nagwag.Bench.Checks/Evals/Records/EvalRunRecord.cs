using System.Text.Json.Serialization;
using LouisAgent.Core.Config.Choices;
using LouisAgent.Core.Pricing.Rates;
using LouisAgent.Core.Usage.Reports;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Bench.Checks.Evals.Records;

/// <summary>
/// A whole run, as its file keeps it: what was asked of which model, every play with the model's own words, and what it
/// cost.
/// </summary>
/// <param name="Conversation">The conversation's name.</param>
/// <param name="Planned">How many times it was to be played.</param>
/// <param name="StartedAt">When the run started.</param>
public sealed record EvalRunRecord(
    string Conversation,
    int Planned,
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset StartedAt)
{
    /// <summary>Whose model was asked; none while no host was made, as with the two after it.</summary>
    public string? Provider { get; init; }

    /// <summary>The model that was asked.</summary>
    public string? Model { get; init; }

    /// <summary>How hard it was told to think before it answers.</summary>
    public ThinkingEffort? Thinking { get; init; }

    /// <summary>
    /// The hash of the prompt and the tools it was sent, so two runs can be told apart by them; none while nothing was
    /// answered.
    /// </summary>
    public string? PromptHash { get; init; }

    /// <summary>The plays that were measured, whole.</summary>
    public IReadOnlyList<EvalPlay> Plays { get; init; } = [];

    /// <summary>Why the run stopped before every play was measured; none when it didn't.</summary>
    public string? Stopped { get; init; }

    /// <summary>The tokens and the cost in US dollars. A cost of none is an unknown one, never nothing.</summary>
    public UsageTotal? Usage { get; init; }

    /// <summary>
    /// How many requests failed after they were asked. With any, the run cost at least what its usage says.
    /// </summary>
    public int FailedRequests { get; init; }

    /// <summary>The currency the person is shown the cost in, with its rate and that rate's day.</summary>
    public DisplayCurrency? ShownIn { get; init; }

    /// <summary>How often each fact was met.</summary>
    public IReadOnlyList<FactCount> Facts =>
    [
        .. Plays.SelectMany(play => play.Turns).SelectMany(turn => turn.Marks).GroupBy(mark => mark.Text)
            .Select(marks => new FactCount(marks.Key, marks.Count(mark => mark.Met), marks.Count()))
    ];

    /// <summary>
    /// What the run came to. While a play is still to come it is unfinished, whatever the others did.
    /// </summary>
    public EvalVerdict Verdict => this switch
    {
        { Stopped: not null } => EvalVerdict.Unfinished,
        // A run with no plays at all would otherwise pass with nothing looked at.
        _ when Plays.Count == 0 || Plays.Count < Planned => EvalVerdict.Unfinished,
        _ when Plays.All(play => play.Passed) => EvalVerdict.Passed,
        _ => EvalVerdict.Missed
    };
}
