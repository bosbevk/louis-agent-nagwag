using LouisAgent.Core.Agent.Turns.Ending;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Usage.Budgets;
using LouisAgent.Core.Usage.Records;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Awake;

/// <summary>
/// What a turn of the AI that is woken costs, by the framework's own count, on a scripted model with the committed
/// prices. No Eye is there, and none is asked.
/// </summary>
public sealed class AwakeAgentTests
{
    /// <summary>What each request says it took.</summary>
    private static UsageDetails Tokens => new() { InputTokenCount = 1000, OutputTokenCount = 100 };

    /// <summary>A second request that is cut off hides nothing of what the first is known to have cost.</summary>
    [Test]
    public async Task ARequestThatIsCutOff_LeavesTheKnownDollars()
    {
        var whole = await TakeTurnAsync();
        var cut = await TakeTurnAsync(model =>
        {
            model.AddDone();
            model.AddHanging(Task.CompletedTask);
        });

        Assert.Multiple(() =>
        {
            Assert.That(whole.Dollars, Is.GreaterThan(0));
            // One of the three requests that the whole turn makes before the framework gives up on it.
            Assert.That(cut, Is.EqualTo(new TurnSpent(whole.Dollars / 3, Unknown: 1)));
        });
    }

    /// <summary>
    /// The first word about the turn's photo counts for the turn, though the AI doesn't ask for it, and one of unknown
    /// cost holds back none of the AI's own requests.
    /// </summary>
    [Test]
    public async Task TheFirstWord_CountsForTheTurn()
    {
        var alone = await TakeTurnAsync();
        var both = await TakeTurnAsync(beside: (0.0001m, 1));

        Assert.That(both, Is.EqualTo(new TurnSpent(alone.Dollars + 0.0001m, Unknown: 1)));
    }

    /// <summary>Once the first word used up what the turn may cost, no request of the AI's own goes.</summary>
    [Test]
    public async Task TheFirstWord_CountsForTheTurnsLimit()
    {
        var spent = await TakeTurnAsync(beside: (1, 0));

        Assert.That(spent, Is.EqualTo(new TurnSpent(1)));
    }

    /// <summary>The action is counted once in the enclosing turn and leaves narration on that same turn.</summary>
    [Test]
    public async Task ACompletedActionRead_CountsOnceAlongsideNarration()
    {
        var alone = await TakeTurnAsync();
        var withAction = await TakeTurnAsync(action: 0.0001m);

        Assert.That(withAction, Is.EqualTo(new TurnSpent(alone.Dollars + 0.0001m)));
    }

    /// <summary>Requests that say what they took and still have no cost are those of a model with no price.</summary>
    [Test]
    public async Task AModelWithNoPrice_IsSaidToHaveNone()
    {
        var spent = await TakeTurnAsync(name: "nobody-knows-this-model");

        Assert.That(spent.HasPrice, Is.False);
    }

    /// <summary>
    /// Has it take one turn on this script, and gives what that cost. Beside it runs what the first word would cost.
    /// </summary>
    /// <param name="script">
    /// What the model replies. Left out it never ends its turn, so the framework asks it twice more and gives up.
    /// </param>
    /// <param name="name">What the model is called, when not by the name it has a price under.</param>
    /// <param name="beside">What is known of the first word's requests, and how many of them nobody knows.</param>
    /// <param name="action">The action request's charge, when one was made.</param>
    private static async Task<TurnSpent> TakeTurnAsync(Action<ScriptedModel>? script = null, string? name = null,
        (decimal Known, int Unknown)? beside = null, decimal? action = null)
    {
        using var photos = new PretendPhotos();
        var folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(Path.Combine(folder, "work"));
        try
        {
            var model = new ScriptedModel { Usage = Tokens };
            script?.Invoke(model);
            using var host = Compose(model, name, photos, folder, out var agent);
            var cost = agent.BeginTurn();
            if (beside is var (known, unknown)) Spend(known, unknown);
            if (action is { } dollars)
            {
                var enclosing = UsageScope.Current;
                await SpendActionAsync(agent, dollars);
                Assert.That(UsageScope.Current, Is.SameAs(enclosing));
            }
            try
            {
                await agent.TakeTurnAsync("Somebody moved.", CancellationToken.None);
            }
            catch (Exception ended) when (ended is OperationCanceledException or OwedToolMissingException
                                              or BudgetReachedException)
            {
                // Each of these ends a turn here, and what it cost is asked after.
            }

            return cost.Read();
        }
        finally
        {
            // Lets go of the run's log file, so its folder can go too.
            AgentLogging.Configure(null);
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Books the action in an async scope like the watch uses.</summary>
    private static async Task SpendActionAsync(AwakeAgent agent, decimal dollars)
    {
        agent.BeginActionRead();
        await Task.Yield();
        Spend(dollars, 0);
    }

    /// <summary>Has the requests beside the turn counted where the framework counts one, as the turn runs.</summary>
    private static void Spend(decimal known, int unknown)
    {
        var turn = UsageScope.Current!;
        var asked = new UsageRecord(DateTimeOffset.UnixEpoch, Round: 1, UsagePurpose.Turn, turn.Host, turn.Session,
            turn.Turn, Task: null, Run: null, Service: null, Model: null, new UsageTokens(null, null, null, null, null),
            DurationMs: 0, Stop: null);
        turn.Add(asked with { Cost = new UsageCost("USD", known, null) });
        for (var request = 0; request < unknown; request++) turn.Add(asked);
    }

    /// <summary>The program's own composition with this model in it, and the AI it would wake.</summary>
    private static IHost Compose(ScriptedModel model, string? name, PretendPhotos photos, string folder,
        out AwakeAgent agent)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = folder,
            DisableDefaults = true
        });
        builder.Configuration.AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Agent:WorkspaceRoot"] = Path.Combine(folder, "work"),
                ["Agent:LogDirectory"] = Path.Combine(folder, "logs"),
                ["Agent:PricesFile"] = RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/prices.json"),
                // Blank, so no exchange rates are fetched from the network.
                ["Agent:RatesUrl"] = "",
                ["Llm:Profiles:anthropic:Provider"] = ScriptedProvider.ProviderName
            });
        if (name is not null) builder.Configuration["Llm:Profiles:anthropic:Model"] = name;

        var limits = ChatLimits.ReadFrom(builder.Configuration);
        var pack = BenchComposition.AddTo(builder, photos.Folder, photos.Viewer, () => TextWriter.Null,
            picturesGoToTheAi: true, limits, with => with.Provider(new ScriptedProvider(model)), wakes: true);
        var host = builder.Build();
        agent = BenchComposition.MakeAwakeAgent(host.Services, pack, limits);
        return host;
    }
}
