using System.Collections.Concurrent;
using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Caching;
using LouisAgent.Core.Llm.Failures;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Llm.Thinking;
using LouisAgent.Core.Llm.ToolChoice;
using LouisAgent.Core.Llm.ToolSearch;
using LouisAgent.Core.Llm.UsageMapping;
using LouisAgent.Core.Logging;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.ModelView;
using Nagwag.Bench.Cli.ModelView.Claims;
using Nagwag.Bench.Cli.Thinking.Failing;
using Nagwag.Bench.Cli.Thinking.Forms;
using Nagwag.Bench.Cli.Thinking.Queueing;
using Nagwag.Bench.Cli.Thinking.Spent;
using Nagwag.Packs.Watch.Movements.Waking.Told.Seen;
using Nagwag.Packs.Watch.Reading.Efforts;

namespace Nagwag.Bench.Cli.Thinking;

/// <summary>
/// A model provider whose thinking a person doesn't see: it asks for none of its text and passes none on, so the chat
/// shows the answer alone. No failure says the key, a woken AI's turn thinks as its own setting says, and the model is
/// given the tools and their answers as <see cref="ModelViewClient"/> has them, and says nothing that no tool told it,
/// as <see cref="ClaimGuardClient"/> sees to. A person whose model can't be reached gets a plain sentence. In all else
/// it is the provider it holds.
/// </summary>
/// <remarks>
/// Decorator (Gang of Four) over the framework's strategy. The framework has no setting that hides a thought it asks
/// for, and it takes a host's provider, so the program names this one.
/// </remarks>
/// <param name="inner">The provider that talks to the model.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0003-provider-strategies.md">the framework's ADR 0003: provider strategies</seealso>
public sealed class UnshownThinkingProvider(ILlmProvider inner) : ILlmProvider
{
    /// <summary>The one line there is for each agent at each server. They live as long as the program does.</summary>
    private static readonly ConcurrentDictionary<LineKey, QuestionLine> Lines = new();

    /// <inheritdoc />
    public string Name => inner.Name;

    /// <summary>
    /// How hard the person's own chat thinks, where they set it for the Manager agent; none leaves it to the profile.
    /// </summary>
    public ReasoningEffort? ManagerEffort { get; init; }

    /// <summary>Who the watch saw last and when, while somebody counts as there; empty else.</summary>
    public Func<string> TellLastSeen { get; init; } = () => "";

    /// <summary>Who the watch's newest look showed, when that was lately; empty else.</summary>
    public Func<string> TellShownLately { get; init; } = () => "";

    /// <summary>Who the newest photos show at the moment it is asked.</summary>
    public Func<SeenLately> TellSeen { get; init; } = () => SeenLately.Nobody;

    /// <summary>Writes words for the person with nobody called by a number.</summary>
    public Func<string, string> NameByClothes { get; init; } = words => words;

    /// <summary>Whether the Eye can't be heard, so that the kept events alone answer the person's line.</summary>
    public Func<bool> IsOfKeptAlone { get; init; } = () => false;

    /// <summary>Whether its models run on a server that a person can start with thinking on or off.</summary>
    public bool HasOwnServer { get; init; }

    /// <summary>How many questions of the Manager agent such a server answers at once, beside the looking.</summary>
    public int ManagerAtOnce { get; init; } = 1;

    /// <summary>Whether the watch goes on, which a person is told when the model can't be reached.</summary>
    public Func<bool> IsWatching { get; init; } = () => false;

    /// <summary>Hears each time a person got the plain sentence in place of an answer.</summary>
    public Action WhenUnreached { get; init; } = () => { };

    /// <summary>
    /// Whether a program measures the answers. A model that can't be reached is then a failure, never an answer.
    /// </summary>
    public bool IsMeasured { get; init; }

    /// <summary>Where it is said that a model gave no answer, and why.</summary>
    internal Func<ILogger> FindLog { get; init; } = AgentLogging.For<UnshownThinkingProvider>;

    /// <summary>The time, for how long a model may say nothing.</summary>
    internal TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <inheritdoc />
    public IChatClient Create(LlmOptions options)
    {
        var answering = new SilentModelClient(inner.Create(options), Clock);
        var view = new ModelViewClient(WatchForThinking(answering, options), Clock);
        var guarded = new ClaimGuardClient(view, TellLastSeen)
        {
            IsOfKeptAlone = IsOfKeptAlone,
            TellShownLately = TellShownLately,
            TellSeen = TellSeen
        };
        var named = new WornNamesClient(guarded, NameByClothes);
        // Kept with the client, so what is learned of this model isn't taken for true of another.
        var usual = ManagerEffort is { } effort ? new LeastThinking(effort) : null;
        var client = new UnshownThinkingClient(
            new TurnThinkingClient(new UnshownKeyClient(named, options.ApiKey), usual));
        // The framework asks a busy model again by itself, and whoever measures reads the failure.
        if (IsMeasured) return client;

        var patient = new RetryingChatClient(client, inner.CreateFailures(options), options.MaxRetries);
        return new PlainFailureClient(client, patient, options.Model, IsWatching, FindLog, WhenUnreached);
    }

    /// <summary>
    /// This client, and where the server is on this computer, asked in a line for each agent, its forms sent whole and
    /// its answers watched for thinking.
    /// </summary>
    private IChatClient WatchForThinking(IChatClient client, LlmOptions options)
    {
        if (!HasOwnServer || !Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var address) ||
            !BenchComposition.IsThisComputer(address)) return client;

        var looking = new OneAtATimeClient(client, LineOf(new LineKey(address.Authority, IsLooking: true, Places: 1)));
        var manager = new OneAtATimeClient(client,
            LineOf(new LineKey(address.Authority, IsLooking: false, ManagerAtOnce)));
        return new SpentThinkingClient(new WholeFormClient(new LineByRoleClient(looking, manager)), FindLog);
    }

    /// <summary>The line of one agent at one server.</summary>
    private static QuestionLine LineOf(LineKey key) => Lines.GetOrAdd(key, one => new QuestionLine(one.Places));

    /// <inheritdoc />
    public IUsageMapper CreateUsageMapper() => inner.CreateUsageMapper();

    /// <inheritdoc />
    public IPromptCachingStrategy CreatePromptCaching(LlmOptions options) => inner.CreatePromptCaching(options);

    /// <inheritdoc />
    public IStaleThinking CreateStaleThinking(LlmOptions options) =>
        new UnshownStaleThinking(inner.CreateStaleThinking(options));

    /// <inheritdoc />
    public IOwedToolChoice CreateOwedToolChoice(LlmOptions options) => inner.CreateOwedToolChoice(options);

    /// <inheritdoc />
    public IToolSearch CreateToolSearch(LlmOptions options) => inner.CreateToolSearch(options);

    /// <inheritdoc />
    public IModelFailures CreateFailures(LlmOptions options) => inner.CreateFailures(options);

    /// <summary>Whose line it is, at which server, and how many questions are answered there at once.</summary>
    private sealed record LineKey(string Address, bool IsLooking, int Places);
}
