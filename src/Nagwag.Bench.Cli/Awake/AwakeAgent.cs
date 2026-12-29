using LouisAgent.Abstractions.Sessions;
using LouisAgent.Core.Agent;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Usage.Records;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Thinking;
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

    /// <summary>What counts a turn the program began, while one runs; none otherwise.</summary>
    private UsageScope? _whole;

    /// <summary>What the turn that ended last cost, in US dollars; none when nobody knows.</summary>
    public decimal? LastTurnCost { get; private set; }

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
        // What the program's own look is known to have cost counts for the turn's limit too.
        var budget = BudgetAfter(limits.TurnDollars, _whole?.Total().Cost ?? 0);
        using var usage = UsageScope.Begin(host: AwakeIdentity.IdentityName, session: _session, turn: _turns,
            check: budget);
        budget.Turn = usage;
        TurnThinkingClient.ThinkAs(_thinking);

        var calls = 0;
        try
        {
            await foreach (var update in _engine.StreamPromptAsync(conversation, message, cancellationToken))
            {
                calls += update.Contents.OfType<FunctionCallContent>().Count();
                // The framework runs a reply's calls only once this loop asks for more, so none past the limit runs.
                if (calls > limits.ToolCalls) throw new InvalidOperationException();
            }
        }
        finally
        {
            LastTurnCost = CostOf(usage);
        }

        _conversation = conversation;
    }

    /// <summary>
    /// Runs a turn the program begins with a look of its own, and counts all that any model is asked in it as one turn.
    /// </summary>
    public async Task CountAsync(Func<Task> turn)
    {
        using var usage = UsageScope.Begin(host: AwakeIdentity.IdentityName, session: _session, turn: _turns + 1);
        _whole = usage;
        try
        {
            await turn();
        }
        finally
        {
            _whole = null;
            LastTurnCost = CostOf(usage);
        }
    }

    /// <summary>What is left of a turn's limit once its look was paid for.</summary>
    internal static TurnBudget BudgetAfter(decimal limit, decimal look) => new(limit - look);

    private static decimal? CostOf(UsageScope usage)
    {
        var spent = usage.Total();
        return spent.Unpriced == 0 ? spent.Cost ?? 0 : null;
    }
}
