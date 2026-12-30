using LouisAgent.Abstractions.Sessions;
using LouisAgent.Core.Agent;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Usage.Records;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Awake.Costs;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking;

namespace Nagwag.Bench.Cli.Awake;

/// <summary>
/// The AI that is woken: a second agent beside the chat's, on the same model, with a conversation of its own that lasts
/// as long as the chat. Its turns are nobody's in the records, since no person asked for them.
/// </summary>
/// <param name="engines">
/// Gives where the framework makes agents. It is asked at the first turn, since there is none before the chat is open.
/// </param>
/// <param name="toolsets">The only toolsets it has.</param>
/// <param name="limits">What one of its turns may use.</param>
internal sealed class AwakeAgent(Func<AgentEngineFactory> engines, IReadOnlyList<string> toolsets, WakeLimits limits)
{
    /// <summary>
    /// How many turns one conversation holds. Each turn sends all of it again, so one that lasted all night would cost
    /// more each time. What it said last goes with every turn anyway.
    /// </summary>
    private const int TurnsInOne = 24;

    /// <summary>What its costs are booked under, apart from the chat's.</summary>
    private readonly string _session = $"{AwakeIdentity.IdentityName}_{Guid.NewGuid():N}";

    private readonly AwakeIdentity _identity = new();
    private readonly LeastThinking _thinking = new(limits.Thinking);
    private AgentEngine? _engine;
    private Conversation? _conversation;
    private int _turns;

    /// <summary>
    /// A turn begins, and this is what it costs. Whatever the caller has a model asked from here on counts for it.
    /// </summary>
    // The scope isn't let go here, since the caller's own method ends it: .NET forgets it as that method returns.
    public ITurnCost BeginTurn() =>
        new CountedTurnCost(UsageScope.Begin(host: AwakeIdentity.IdentityName, session: _session, turn: _turns + 1));

    /// <summary>Counts an optional action call without resetting the current turn's spending.</summary>
    public void BeginActionRead() => BeginBudgetedTurn(_turns + 1);

    /// <summary>
    /// Has it take one turn on this. What it writes beside its tools' arguments goes nowhere. It ends in an error when
    /// the turn goes over what it may use.
    /// </summary>
    public async Task TakeTurnAsync(string message, CancellationToken cancellationToken)
    {
        _engine ??= engines().GetOrCreate(toolsets, _identity.DefaultVoice);
        var conversation = _conversation is { } last && _turns % TurnsInOne != 0 ? last : _engine.StartConversation();
        // Gone on with only once this turn ended well: a broken one may leave a call without its answer.
        _conversation = null;
        _turns++;

        using var principal = TurnPrincipal.Use(null);
        using var identity = TurnIdentity.Use(TurnIdentity.Of(_identity));
        // Inside the scope of the turn that began, which hears of every request of this one too.
        using var usage = BeginBudgetedTurn(_turns);
        TurnThinkingClient.ThinkAs(_thinking);

        var calls = 0;
        await foreach (var update in _engine.StreamPromptAsync(conversation, message, cancellationToken))
        {
            calls += update.Contents.OfType<FunctionCallContent>().Count();
            // The framework runs a reply's calls only once this loop asks for more, so none past the limit runs.
            if (calls > limits.ToolCalls) throw new InvalidOperationException();
        }

        _conversation = conversation;
    }

    /// <summary>Checks the whole turn's spend before each request in this scope.</summary>
    private UsageScope BeginBudgetedTurn(int turn)
    {
        var budget = new TurnBudget(limits.TurnDollars, UsageScope.Current);
        var usage = UsageScope.Begin(host: AwakeIdentity.IdentityName, session: _session, turn: turn, check: budget);
        budget.Turn = usage;
        return usage;
    }
}
