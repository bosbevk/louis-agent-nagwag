using LouisAgent.Core.Agent.Turns.Ending;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Usage.Records;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Bench.Testing.Pictures.Leaks;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Telling.Sources;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Awake;

/// <summary>
/// What a turn of the AI that is woken costs, by the framework's own count, on a scripted model with the committed
/// prices. It is counted and holds nothing back. No Eye is there, and none is asked.
/// </summary>
public sealed class AwakeAgentTests
{
    /// <summary>How often the framework asks a model that never ends its turn before it gives up on it.</summary>
    private const int AsksOfOneThatNeverEnds = 3;

    /// <summary>What each request says it took.</summary>
    private static UsageDetails Tokens => new() { InputTokenCount = 1000, OutputTokenCount = 100 };

    /// <summary>A request that is cut off is counted with no cost, beside the known cost of the one before.</summary>
    [Test]
    public async Task ARequestThatIsCutOff_IsCountedAsUnknown()
    {
        var requests = await TakeTurnAsync(model =>
        {
            model.AddDone();
            model.AddHanging(Task.CompletedTask);
        });

        Assert.That(requests.Select(request => request.Cost?.Amount > 0), Is.EqualTo((bool[])[true, false]));
    }

    /// <summary>
    /// What was asked beside the turn is counted with it, and however much that cost, known or not, the AI's own
    /// requests all go.
    /// </summary>
    [Test]
    public async Task WhateverWasSpent_NoRequestIsHeldBack()
    {
        var requests = await TakeTurnAsync(beside: [100m, null]);

        Assert.Multiple(() =>
        {
            Assert.That(requests, Has.Count.EqualTo(2 + AsksOfOneThatNeverEnds));
            Assert.That(requests.Count(request => request.Cost is null), Is.EqualTo(1));
            Assert.That(requests.Sum(request => request.Cost?.Amount ?? 0), Is.GreaterThan(100));
        });
    }

    /// <summary>The requests of a model with no price are counted by what they took, and no cost is made up.</summary>
    [Test]
    public async Task AModelWithNoPrice_IsCountedWithoutACost()
    {
        var requests = await TakeTurnAsync(name: "nobody-knows-this-model");

        Assert.That(requests.Select(request => (request.Tokens.Input, request.Cost)),
            Is.EqualTo(Enumerable.Repeat(((long?)1000, (UsageCost?)null), AsksOfOneThatNeverEnds)));
    }

    /// <summary>
    /// Every wake begins a new conversation, also after one that ended well: it holds that wake's message alone, and
    /// nothing that was said or answered in an earlier one.
    /// </summary>
    [Test]
    public async Task EachWake_BeginsANewConversation()
    {
        var model = new ScriptedModel { Usage = Tokens };
        await AskAsync(model, name: null, async (agent, pack) =>
        {
            var watch = PartsOf(pack);
            foreach (var moved in (string[])["A first movement.", "A second movement."])
            {
                // No Eye is there, so an end that needs no photo is the one that ends the turn well.
                watch.Turn.Begin(new PhotoAttempt(watch.Hold, () => false), new AskingRoom(0, CancellationToken.None));
                model.AddReply(new FunctionCallContent("", "Conclude",
                    new Dictionary<string, object?> { ["finding"] = "CannotTell", ["answer"] = "Words of a wake." }));
                await agent.TakeTurnAsync(moved, CancellationToken.None);
            }
        });

        var first = MessagesOf(model.Requests.All[0]);
        var second = model.Requests.All.Select(MessagesOf).First(sent => sent.Contains("A second movement."));
        Assert.Multiple(() =>
        {
            Assert.That(first, Does.Contain("A first movement."));
            Assert.That(second, Does.Not.Contain("A first movement."));
            Assert.That(second, Does.Not.Contain("Words of a wake."));
        });
    }

    /// <summary>
    /// The watchman's own instructions, settings and tools, as the program hands them to a model, hold nothing that
    /// the search for a photo would find.
    /// </summary>
    [Test]
    public async Task WhatAWakeSends_HoldsNothingOfAPhoto()
    {
        var model = new ScriptedModel { Usage = Tokens };
        await AskAsync(model, name: null, async (agent, _) =>
        {
            try
            {
                await agent.TakeTurnAsync("Somebody moved.", CancellationToken.None);
            }
            catch (OwedToolMissingException)
            {
                // It said nothing to end with, and what it was sent is asked after.
            }
        });

        var search = new LeakSearch([0xFF, 0xD8, 0xFF], "pretend-photos-");
        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All[0].Parts.Keys, Does.Contain("tool LookNow"));
            Assert.That(model.Requests.All.SelectMany(search.FindIn), Is.Empty);
        });
    }

    /// <summary>What the watch works with in this pack, for the turn that the AI's own tools write in.</summary>
    private static AwakeParts PartsOf(WatchPack pack) => pack.MakeParts(HealthRead.Unread(new TimeoutException()),
        NullLogger.Instance, host: null!, new MovementLines(_ => { }, TimeProvider.System));

    /// <summary>All the messages of a request, without its system prompt and its tools.</summary>
    private static string MessagesOf(KeptRequest request) => string.Join('\n',
        request.Parts.Where(part => part.Key.StartsWith("message ")).Select(part => part.Value));

    /// <summary>Has it take one turn on this script, and gives the requests that were counted for it.</summary>
    /// <param name="script">
    /// What the model replies. Left out it never ends its turn, so the framework asks it twice more and gives up.
    /// </param>
    /// <param name="name">What the model is called, when not by the name it has a price under.</param>
    /// <param name="beside">What each request beside the turn cost, none for one that nobody knows the cost of.</param>
    private static async Task<IReadOnlyList<UsageRecord>> TakeTurnAsync(Action<ScriptedModel>? script = null,
        string? name = null, params IReadOnlyList<decimal?> beside)
    {
        var model = new ScriptedModel { Usage = Tokens };
        script?.Invoke(model);
        IReadOnlyList<UsageRecord> counted = [];
        await AskAsync(model, name, async (agent, _) =>
        {
            agent.BeginTurn();
            var turn = UsageScope.Current!;
            foreach (var cost in beside) Spend(turn, cost);
            try
            {
                await agent.TakeTurnAsync("Somebody moved.", CancellationToken.None);
            }
            catch (Exception ended) when (ended is OperationCanceledException or OwedToolMissingException)
            {
                // Each of these ends a turn here, and what was counted is asked after.
            }

            counted = [.. turn.Records];
        });
        return counted;
    }

    /// <summary>Does this with the AI the program would wake, on this model and in a folder that goes after.</summary>
    private static async Task AskAsync(ScriptedModel model, string? name,
        Func<AwakeAgent, WatchPack, Task> ask)
    {
        using var photos = new PretendPhotos();
        var folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(Path.Combine(folder, "work"));
        try
        {
            using var host = Compose(model, name, photos, folder, out var agent, out var pack);
            await ask(agent, pack);
        }
        finally
        {
            // Lets go of the run's log file, so its folder can go too.
            AgentLogging.Configure(null);
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Has a request beside the turn counted where the framework counts one, as the turn runs.</summary>
    private static void Spend(UsageScope turn, decimal? cost)
    {
        var asked = new UsageRecord(DateTimeOffset.UnixEpoch, Round: 1, UsagePurpose.Turn, turn.Host, turn.Session,
            turn.Turn, Task: null, Run: null, Service: null, Model: null, new UsageTokens(null, null, null, null, null),
            DurationMs: 0, Stop: null);
        turn.Add(cost is { } dollars ? asked with { Cost = new UsageCost("USD", dollars, null) } : asked);
    }

    /// <summary>The program's own composition with this model in it, and the AI it would wake.</summary>
    private static IHost Compose(ScriptedModel model, string? name, PretendPhotos photos, string folder,
        out AwakeAgent agent, out WatchPack pack)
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
                ["Llm:Profiles:anthropic:Provider"] = ScriptedProvider.ProviderName,
                // The scripted model is in this process, whatever address its profile holds.
                [PictureConsent.StayHere] = "false"
            });
        if (name is not null) builder.Configuration["Llm:Profiles:anthropic:Model"] = name;

        var limits = ChatLimits.ReadFrom(builder.Configuration);
        pack = BenchComposition.AddTo(builder, photos.Folder, photos.Viewer, () => TextWriter.Null,
            picturesGoToTheAi: true, limits, with => with.Provider(new ScriptedProvider(model)), wakes: true);
        var host = builder.Build();
        // Makes the models, which the pack's own parts ask for.
        host.Services.GetRequiredService<AgentHostContext>();
        agent = BenchComposition.MakeAwakeAgent(host.Services, pack, limits);
        return host;
    }
}
