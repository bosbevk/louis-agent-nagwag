using LouisAgent.Choices;
using LouisAgent.Core.Agent;
using LouisAgent.Core.Agent.Toolsets;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Mcp;
using LouisAgent.SessionStream.Wire.Replies.Approvals;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli;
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

    /// <summary>Opens a chat on the committed settings alone.</summary>
    public static Task RunAsync(Func<BenchChat, Task> chat) => RunAsync([], chat);

    /// <summary>
    /// Opens a chat with the Eye that is running, these settings laid over the committed ones, hands it to the test,
    /// and closes it. It fails when the agent can't use the Eye's tools as they are served.
    /// </summary>
    public static async Task RunAsync(Dictionary<string, string?> settings, Func<BenchChat, Task> chat)
    {
        var folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var model = new ScriptedModel();
        try
        {
            var host = await ComposeAsync(folder, settings, model);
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

    /// <summary>The person writes, and the model makes this one call.</summary>
    public Task<CallOutcome> CallAsync(EyeCall call) => CallInTurnAsync(call);

    /// <summary>
    /// The person writes once, and the model makes these calls one after another, each as soon as it has read what the
    /// one before came to.
    /// </summary>
    public Task<CallOutcome> CallInTurnAsync(params IReadOnlyList<EyeCall> calls)
    {
        foreach (var call in calls)
            _model.AddReply(Written(call));
        return WriteAsync();
    }

    /// <summary>The person writes, and the model makes all of these calls in one reply.</summary>
    public Task<CallOutcome> CallTogetherAsync(params IReadOnlyList<EyeCall> calls)
    {
        _model.AddReply(calls.Select(Written));
        return WriteAsync();
    }

    /// <summary>The person gives this answer to every call that waits, and the chat goes on.</summary>
    public Task<CallOutcome> AnswerAsync(ApprovalChoice choice, CallOutcome waiting)
    {
        foreach (var asked in waiting.Asked)
            Answer(choice, asked);
        return ReadTurnAsync(_engine.StreamAnswersAsync(_conversation));
    }

    /// <summary>The person answers this one call, and the chat waits for the rest.</summary>
    public void Answer(ApprovalChoice choice, AskedCall asked)
    {
        var receipt = _engine.AnswerApproval(_conversation, asked.RequestId, choice);

        Assert.That(receipt.Status, Is.EqualTo(ApprovalAnswerStatus.Recorded), $"The answer to {asked.Call}");
    }

    /// <summary>The person writes a line, which sets the model going.</summary>
    private Task<CallOutcome> WriteAsync() => ReadTurnAsync(_engine.StreamPromptAsync(_conversation, "Go on."));

    /// <summary>Follows a turn until it stops, and gives back what it came to.</summary>
    private async Task<CallOutcome> ReadTurnAsync(IAsyncEnumerable<ChatResponseUpdate> turn)
    {
        _model.ForgetLastRead();

        List<AskedCall> asked = [];
        await foreach (var update in turn)
            asked.AddRange(update.Contents.OfType<ToolApprovalRequestContent>().Select(AskedCall.Of));
        return new CallOutcome(_model.LastRead, asked);
    }

    /// <summary>The call as the model writes it, under the name it knows the tool by.</summary>
    private static FunctionCallContent Written(EyeCall call) =>
        new(Guid.NewGuid().ToString("N"), ServerToolName.Of(Toolset, call.Tool.Wire()), call.Arguments);

    /// <summary>
    /// The host as the program makes it, on the committed settings and the test's own, never this machine's, with its
    /// logs and its working folder in the test's.
    /// </summary>
    private static async Task<IHost> ComposeAsync(string folder, Dictionary<string, string?> settings,
        ScriptedModel model)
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
        builder.Configuration.AddInMemoryCollection(forThisTest).AddInMemoryCollection(settings);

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
