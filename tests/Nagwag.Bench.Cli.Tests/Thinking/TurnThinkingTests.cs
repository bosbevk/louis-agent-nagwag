using LouisAgent.Core.Agent.Turns.Ending;
using LouisAgent.Core.Logging;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Testing;
using System.Net;

namespace Nagwag.Bench.Cli.Tests.Thinking;

/// <summary>
/// How hard the AI that is woken thinks, through the program's own composition and a scripted model whose profile
/// thinks at medium. No Eye is there, and none is asked.
/// </summary>
public sealed class TurnThinkingTests
{
    private readonly List<(ReasoningEffort? Effort, bool MustCall)> _asked = [];

    /// <summary>The effort a person wrote for the Manager agent; none when they wrote none.</summary>
    private string? _managersEffort;

    /// <summary>Forgets what another test's model was asked, and how its agent was set.</summary>
    [SetUp]
    public void Forget()
    {
        _asked.Clear();
        _managersEffort = null;
    }

    /// <summary>An effort written for the Manager agent wins over the woken AI's own setting.</summary>
    [TestCase("high", "off", ReasoningEffort.High)]
    [TestCase("off", "medium", ReasoningEffort.None)]
    public async Task TheManagersEffort_WinsOverTheWokenAis(string managers, string setting, ReasoningEffort effort)
    {
        _managersEffort = managers;

        await TakeTurnsAsync(setting, turns: 1);

        Assert.That(_asked.Where(ask => !ask.MustCall).Select(ask => ask.Effort),
            Is.Not.Empty.And.All.EqualTo(effort));
    }

    /// <summary>
    /// The person's chat thinks as the Manager agent is set, over its profile. A model that has no off is asked with
    /// the least it takes, and a request with no tools, as a photo's reading is, goes on as it came.
    /// </summary>
    [Test]
    public async Task ThePersonsChat_ThinksAsTheManagerIsSet([Values] bool takesNone)
    {
        using var client = new TurnThinkingClient(Model(takesNone), new LeastThinking(ReasoningEffort.None));
        var medium = new ReasoningOptions { Effort = ReasoningEffort.Medium };
        var tool = AIFunctionFactory.Create(() => "", "Look");

        await client.GetStreamingResponseAsync([new ChatMessage(ChatRole.User, "Who is there?")],
            new ChatOptions { Reasoning = medium, Tools = [tool] }).ToListAsync();
        await client.GetResponseAsync([new ChatMessage(ChatRole.User, "Read this.")],
            new ChatOptions { Reasoning = medium });

        ReasoningEffort?[] expected = takesNone
            ? [ReasoningEffort.None, ReasoningEffort.Medium]
            : [ReasoningEffort.None, ReasoningEffort.Low, ReasoningEffort.Medium];
        Assert.That(_asked.Select(ask => ask.Effort), Is.EqualTo(expected));
    }

    /// <summary>
    /// A woken AI doesn't think unless its setting says so, whatever its profile says. A request that forces a tool is
    /// left as the framework made it.
    /// </summary>
    [TestCase(null, ReasoningEffort.None)]
    [TestCase("off", ReasoningEffort.None)]
    [TestCase("low", ReasoningEffort.Low)]
    public async Task TheWokenAi_ThinksAsItsOwnSettingSays(string? setting, ReasoningEffort effort)
    {
        await TakeTurnsAsync(setting, turns: 1);

        Assert.That(_asked.Where(ask => !ask.MustCall).Select(ask => ask.Effort),
            Is.Not.Empty.And.All.EqualTo(effort));
        Assert.That(_asked.Where(ask => ask.MustCall).Select(ask => ask.Effort), Has.All.Null);
    }

    /// <summary>
    /// A model that takes no request without thinking is asked with the least there is, and not turned down again.
    /// </summary>
    [Test]
    public async Task AModelThatAlwaysThinks_IsAskedWithTheLeast()
    {
        await TakeTurnsAsync(setting: null, turns: 2, takesNone: false);

        var asked = _asked.Where(ask => !ask.MustCall).Select(ask => ask.Effort).ToList();
        Assert.That(asked, Has.Count.GreaterThan(2));
        Assert.That(asked[0], Is.EqualTo(ReasoningEffort.None));
        Assert.That(asked.Skip(1), Has.All.EqualTo(ReasoningEffort.Low));
    }

    /// <summary>Outside a woken AI's turn a request goes on as it came, as the person's own chat asks.</summary>
    [Test]
    public async Task ThePersonsChat_KeepsItsProfiles()
    {
        using var client = new TurnThinkingClient(Model(takesNone: true), usual: null);
        await client.GetStreamingResponseAsync([new ChatMessage(ChatRole.User, "Who is there?")],
            new ChatOptions { Reasoning = new ReasoningOptions { Effort = ReasoningEffort.Medium } }).ToListAsync();

        Assert.That(_asked.Single().Effort, Is.EqualTo(ReasoningEffort.Medium));
    }

    /// <summary>A model that keeps how hard it was asked to think, and may turn down not to think at all.</summary>
    private ScriptedModel Model(bool takesNone) => new()
    {
        Usage = new UsageDetails { InputTokenCount = 100, OutputTokenCount = 10 },
        Standing = (_, options, _) =>
        {
            var effort = options?.Reasoning?.Effort;
            _asked.Add((effort, options?.ToolMode is RequiredChatToolMode));
            if (takesNone || effort is not ReasoningEffort.None) return null;
            return Task.FromException<AIContent>(new HttpRequestException(null, null, HttpStatusCode.BadRequest));
        }
    };

    /// <summary>Has the woken AI take turns that it never ends, which the framework then ends for it.</summary>
    private async Task TakeTurnsAsync(string? setting, int turns, bool takesNone = true)
    {
        using var photos = new PretendPhotos();
        var folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(Path.Combine(folder, "work"));
        try
        {
            using var host = Compose(Model(takesNone), setting, photos, folder, out var agent);
            for (var turn = 0; turn < turns; turn++) await TakeOneAsync(agent);
        }
        finally
        {
            // Lets go of the run's log file, so its folder can go too.
            AgentLogging.Configure(null);
            Directory.Delete(folder, recursive: true);
        }
    }

    private static async Task TakeOneAsync(AwakeAgent agent)
    {
        try
        {
            await agent.TakeTurnAsync("Somebody moved.", CancellationToken.None);
        }
        catch (OwedToolMissingException)
        {
            // The framework asked it for the turn's end and got none, which is how such a turn ends.
        }
    }

    /// <summary>The program's own composition with this model in it, and the AI it would wake.</summary>
    private IHost Compose(ScriptedModel model, string? thinking, PretendPhotos photos, string folder,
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
                ["Llm:Profiles:anthropic:Provider"] = ScriptedProvider.ProviderName,
                ["Llm:Profiles:anthropic:Thinking"] = "medium"
            });
        if (thinking is not null) builder.Configuration["Awake:Thinking"] = thinking;
        if (_managersEffort is not null) builder.Configuration["Agents:ManagerAgent:Effort"] = _managersEffort;

        var limits = ChatLimits.ReadFrom(builder.Configuration);
        var pack = BenchComposition.AddTo(builder, photos.Folder, photos.Viewer, () => TextWriter.Null,
            picturesGoToTheAi: true, limits,
            with => with.Provider(new UnshownThinkingProvider(new ScriptedProvider(model))
            {
                ManagerEffort = limits.ManagerEffort
            }), wakes: true);
        var host = builder.Build();
        agent = BenchComposition.MakeAwakeAgent(host.Services, pack, limits);
        return host;
    }
}
