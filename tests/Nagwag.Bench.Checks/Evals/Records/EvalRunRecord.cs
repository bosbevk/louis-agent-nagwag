using System.Text.Json.Serialization;
using LouisAgent.Core.Config.Choices;
using LouisAgent.Core.Pricing.Rates;
using LouisAgent.Core.Usage.Reports;
using Nagwag.Bench.Checks.Evals.Records.Plays;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Files;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Bench.Checks.Evals.Records;

/// <summary>
/// A whole run, as its file keeps it: what was asked of which model, every conversation with its plays, and what it all
/// cost.
/// </summary>
/// <param name="Name">What was played: a conversation's id, or <see cref="EvalFile.All"/>.</param>
/// <param name="Conversations">
/// Every conversation that was to be played, from the start, so one that was never reached shows as not measured.
/// </param>
/// <param name="StartedAt">When the run started.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0134-an-eval-is-one-file-of-conversations.md">the framework's ADR 0134: an eval is one file of conversations</seealso>
public sealed record EvalRunRecord(
    string Name,
    IReadOnlyList<ConversationRecord> Conversations,
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset StartedAt) : IKeptRun<EvalRunRecord>
{
    /// <summary>Whose model was asked; none while no host was made, as with the two after it.</summary>
    [JsonRequired]
    public string? Provider { get; init; }

    /// <summary>The model that was asked.</summary>
    [JsonRequired]
    public string? Model { get; init; }

    /// <summary>How hard it was told to think before it answers.</summary>
    [JsonRequired]
    public ThinkingEffort? Thinking { get; init; }

    /// <summary>
    /// The hash of the prompt and the tools it was sent, so two runs can be told apart by them; none while nothing was
    /// answered.
    /// </summary>
    [JsonRequired]
    public string? PromptHash { get; init; }

    /// <summary>Why the run stopped before every play was measured; none when it didn't.</summary>
    [JsonRequired]
    public string? Stopped { get; init; }

    /// <summary>The tokens and the cost in US dollars. A cost of none is an unknown one, never nothing.</summary>
    [JsonRequired]
    public UsageTotal? Usage { get; init; }

    /// <summary>
    /// How many requests failed after they were asked. With any, the run cost at least what its usage says.
    /// </summary>
    [JsonRequired]
    public int FailedRequests { get; init; }

    /// <summary>The currency the person is shown the cost in, with its rate and that rate's day.</summary>
    [JsonRequired]
    public DisplayCurrency? ShownIn { get; init; }

    /// <summary>How many plays there were to be, of all the conversations together.</summary>
    public int Planned => Conversations.Sum(conversation => conversation.Planned);

    /// <summary>How many of them were measured.</summary>
    public int Measured => Conversations.Sum(conversation => conversation.Plays.Count);

    /// <summary>
    /// What the run came to. It passes only when every conversation did, and while one is still to come it is
    /// unfinished, whatever the others did.
    /// </summary>
    public EvalVerdict Verdict => this switch
    {
        { Stopped: not null } or { Conversations.Count: 0 } => EvalVerdict.Unfinished,
        _ when Conversations.Any(told => told.Verdict == EvalVerdict.Unfinished) => EvalVerdict.Unfinished,
        _ when Conversations.All(told => told.Verdict == EvalVerdict.Passed) => EvalVerdict.Passed,
        _ => EvalVerdict.Missed
    };

    /// <summary>The run of these conversations, with nothing played yet.</summary>
    public static EvalRunRecord Of(IReadOnlyList<EvalConversation> conversations, DateTimeOffset startedAt)
    {
        var name = conversations.Count == 1 ? conversations[0].Id : EvalFile.All;
        List<ConversationRecord> planned =
            [.. conversations.Select(conversation => new ConversationRecord(conversation.Id, conversation.Repeats))];
        return new EvalRunRecord(name, planned, startedAt);
    }

    /// <summary>What the run holds of this conversation.</summary>
    public ConversationRecord Find(string id) => Conversations.First(conversation => conversation.Id == id);

    /// <inheritdoc />
    public EvalRunRecord Stop(string why) => this with { Stopped = Stopped is null ? why : $"{Stopped}\n{why}" };

    /// <summary>The run with one more play of this conversation in it.</summary>
    public EvalRunRecord With(string id, EvalPlay play) => this with
    {
        Conversations =
        [
            .. Conversations.Select(kept => kept.Id == id ? kept with { Plays = [.. kept.Plays, play] } : kept)
        ]
    };
}
