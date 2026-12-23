using LouisAgent.Choices;
using LouisAgent.Core.Agent;
using LouisAgent.Core.Agent.Toolsets;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Model;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Chat;

/// <summary>
/// A chat with the bench's own agent, on its own composition and its committed settings, with only its model played
/// by the test and the Eye's tools accepted as a person accepts them.
/// </summary>
internal sealed class BenchChat
{
    /// <summary>The one toolset the bench names, which its tools' names start with.</summary>
    private static readonly string Toolset = BenchComposition.Toolsets.Single();

    private readonly ScriptedModel _model;
    private readonly AgentEngine _engine;
    private readonly Conversation _conversation;

    /// <summary>A new chat on this engine, whose model this is.</summary>
    private BenchChat(ScriptedModel model, AgentEngine engine)
    {
        _model = model;
        _engine = engine;
        _conversation = engine.StartConversation();
    }

    /// <summary>The names of the tools the model was last offered.</summary>
    public IReadOnlyList<string> Offered => _model.Offered;

    /// <summary>
    /// Opens a chat with the Eye that is running, hands it to the test, and closes it. It fails when the agent can't
    /// use the Eye's tools as they are served.
    /// </summary>
    public static async Task RunAsync(Func<BenchChat, Task> chat)
    {
        var folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var model = new ScriptedModel();
        try
        {
            var host = await ComposeAsync(folder, model);
            await host.RunAgentAsync((context, _) =>
                chat(new BenchChat(model, context.Engines.GetOrCreate(BenchComposition.Toolsets))));
        }
        catch (ToolsetException unusable)
        {
            Assert.Fail($"The bench's agent can't use the Eye's tools: {unusable.Message}");
        }
        finally
        {
            // Lets go of the run's log file, so its folder can go too.
            AgentLogging.Configure(null);
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Has the model call this tool of the Eye's, and gives back what came of it.</summary>
    public async Task<CallOutcome> CallAsync(DeviceTool tool, Dictionary<string, object?>? arguments = null)
    {
        _model.CallNext(ServerToolName.Of(Toolset, tool.Wire()), arguments);

        var asked = false;
        await foreach (var update in _engine.StreamPromptAsync(_conversation, "Go on."))
            asked |= update.Contents.OfType<ToolApprovalRequestContent>().Any();
        return new CallOutcome(_model.LastRead, asked);
    }

    /// <summary>
    /// The host as the program makes it, on the committed settings alone, never this machine's own, with its logs and
    /// its working folder in the test's.
    /// </summary>
    private static async Task<IHost> ComposeAsync(string folder, ScriptedModel model)
    {
        var workspace = Path.Combine(folder, "workspace");
        Directory.CreateDirectory(workspace);
        var bare = new HostApplicationBuilderSettings
        {
            ContentRootPath = workspace,
            DisableDefaults = true
        };
        var builder = Host.CreateApplicationBuilder(bare);
        builder.Configuration.AddJsonFile(BenchProgram.PathOf("appsettings.json"));

        var forThisTest = new Dictionary<string, string?>
        {
            ["Agent:WorkspaceRoot"] = workspace,
            ["Agent:LogDirectory"] = Path.Combine(folder, "logs"),
            ["Agent:PricesFile"] = BenchProgram.PathOf("prices.json"),
            // Blank, so no exchange rates are fetched from the network.
            ["Agent:RatesUrl"] = "",
            ["Llm:Profiles:anthropic:Provider"] = ScriptedProvider.ProviderName,
            [McpServersOptions.KeyOf(Toolset, nameof(McpServerOptions.Hash))] = await AcceptAsync(builder.Configuration)
        };
        builder.Configuration.AddInMemoryCollection(forThisTest);

        builder.AddLouisAgent(agent =>
        {
            BenchComposition.Compose(agent);
            agent.Provider(new ScriptedProvider(model));
        });
        return builder.Build();
    }

    /// <summary>Accepts the tools the settings name as the running Eye words them now, as a person would.</summary>
    private static Task<string> AcceptAsync(IConfiguration settings)
    {
        var eye = settings.GetSection(McpServersOptions.KeyOf(Toolset)).Get<McpServerOptions>();

        Assert.That(eye?.Address, Is.Not.Null, $"The committed settings give no address for the server {Toolset}.");
        return PretendEye.HashOfAsync(new Uri(eye!.Address!), eye.Tools);
    }
}
