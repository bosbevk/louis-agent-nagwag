using System.Text.Json.Serialization;
using Nagwag.Bench.Checks.Evals.Records.Plays;

namespace Nagwag.Bench.Checks.Evals.Records;

/// <summary>
/// One conversation of a run: how often it was to be played, and every play of it that was measured, with the model's
/// own words.
/// </summary>
/// <param name="Id">The conversation's id in the eval file.</param>
/// <param name="Planned">How many times it was to be played.</param>
public sealed record ConversationRecord(string Id, int Planned)
{
    /// <summary>The plays that were measured, whole. None, and nothing is known of this conversation.</summary>
    [JsonRequired]
    public IReadOnlyList<EvalPlay> Plays { get; init; } = [];

    /// <summary>How many of them met every fact.</summary>
    public int Right => Plays.Count(play => play.Passed);

    /// <summary>How often each fact was met.</summary>
    public IReadOnlyList<FactCount> Facts =>
    [
        .. Plays.SelectMany(play => play.Turns).SelectMany(turn => turn.Marks).GroupBy(mark => mark.Text)
            .Select(marks => new FactCount(marks.Key, marks.Count(mark => mark.Met), marks.Count()))
    ];

    /// <summary>
    /// What the conversation came to. While a play is still to come it is unfinished, whatever the others did.
    /// </summary>
    public EvalVerdict Verdict => this switch
    {
        // One with no plays at all would otherwise pass with nothing looked at.
        _ when Plays.Count == 0 || Plays.Count < Planned => EvalVerdict.Unfinished,
        _ when Right == Plays.Count => EvalVerdict.Passed,
        _ => EvalVerdict.Missed
    };
}
