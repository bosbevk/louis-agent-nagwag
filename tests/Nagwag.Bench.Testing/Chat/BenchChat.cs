using LouisAgent.Cli;
using LouisAgent.Cli.Lines;
using LouisAgent.Core.Agent;
using LouisAgent.Core.Agent.Approvals;
using LouisAgent.Core.Agent.Toolsets;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Mcp;
using LouisAgent.Core.Usage.Records;
using LouisAgent.SessionStream.Wire.Replies.Approvals;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Approvals;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Telling;

namespace Nagwag.Bench.Testing.Chat;

/// <summary>
/// A chat with the bench's own agent, on its own composition and its committed settings, with only its model played
/// by the test and the Eye's tools accepted as a person accepts them.
/// </summary>
public sealed class BenchChat
{
    private readonly ScriptedModel _model;
    private readonly AgentEngine _engine;
    private readonly Conversation _conversation;

    /// <summary>What this chat's costs are booked under, as the terminal's chat names itself.</summary>
    private readonly string _session = Guid.NewGuid().ToString("N");

    /// <summary>How many messages the person wrote so far.</summary>
    private int _messages;

    /// <summary>A new chat on this engine, whose model this is.</summary>
    private BenchChat(ScriptedModel model, AgentEngine engine)
    {
        _model = model;
        _engine = engine;
        _conversation = engine.StartConversation();
    }

    /// <summary>The bench's own rule for what waits for a yes.</summary>
    public static IApprovalPolicy Rule { get; } = new AskBeforeActing(BenchComposition.Eye);

    /// <summary>The names of the tools the model was last offered.</summary>
    public IReadOnlyList<string> Offered => _model.Offered;

    /// <summary>All the model was sent so far.</summary>
    public KeptRequests Sent => _model.Requests;

    /// <summary>
    /// The chat's tools for its Eye, for a test that starts what the program starts beside its chat; none in a chat
    /// that was given no place for its photos.
    /// </summary>
    public WatchPack? Pack { get; private init; }

    /// <summary>What the chat's host holds, for the same test; none in a chat that has no such pack.</summary>
    internal IServiceProvider? Services { get; private init; }

    /// <summary>Opens a chat on the committed settings alone.</summary>
    public static Task RunAsync(Func<BenchChat, Task> chat) => RunAsync([], chat);

    /// <summary>Opens a chat on the committed settings, whose photos are kept and opened here.</summary>
    public static Task RunAsync(PretendPhotos photos, Func<BenchChat, Task> chat) =>
        RunAsync(new ScriptedModel(), [], photos, chat);

    /// <summary>
    /// Opens a chat with the Eye that is running, these settings laid over the committed ones, hands it to the test,
    /// and closes it. It fails when the agent can't use the Eye's tools as they are served.
    /// </summary>
    public static Task RunAsync(Dictionary<string, string?> settings, Func<BenchChat, Task> chat)
    {
        var model = new ScriptedModel();
        return RunEngineAsync(model, settings, BenchComposition.Toolsets,
            (engine, _) => chat(new BenchChat(model, engine)));
    }

    /// <summary>The same, on an Eye of this kind, which must be the one running.</summary>
    public static Task RunOnAsync(bool hasNoMotors, Dictionary<string, string?> settings,
        Func<BenchChat, Task> chat)
    {
        var model = new ScriptedModel();
        return RunHostAsync(model, settings, host => host.RunAgentAsync((context, _) =>
            chat(new BenchChat(model, context.Engines.GetOrCreate(BenchComposition.Toolsets)))),
            hasNoMotors: hasNoMotors);
    }

    /// <summary>
    /// Opens a chat with this model, these settings laid over the committed ones, whose photos are kept and opened
    /// here.
    /// </summary>
    public static Task RunAsync(ScriptedModel model, Dictionary<string, string?> settings, PretendPhotos photos,
        Func<BenchChat, Task> chat) =>
        RunHostAsync(model, settings, host => host.RunAgentAsync((context, _) =>
            chat(new BenchChat(model, context.Engines.GetOrCreate(BenchComposition.Toolsets))
            {
                Pack = host.Services.GetRequiredService<WatchPack>(),
                Services = host.Services
            })), photos: photos);

    /// <summary>
    /// Opens a chat on the committed settings, with this rule for what waits for a yes in place of the bench's own.
    /// </summary>
    public static Task RunAsync(IApprovalPolicy policy, Func<BenchChat, Task> chat)
    {
        var model = new ScriptedModel();
        return RunHostAsync(model, [], host => host.RunAgentAsync((context, _) =>
            chat(new BenchChat(model, context.Engines.GetOrCreate(BenchComposition.Toolsets)))), policy);
    }

    /// <summary>
    /// Hands over the bench's own engine, on the committed settings and with this model in it, for whoever keeps a
    /// chat of their own, and the viewer its photos open in.
    /// </summary>
    public static Task RunEngineAsync(ScriptedModel model, Func<AgentEngine, PretendViewer, Task> run) =>
        RunEngineAsync(model, [], BenchComposition.Toolsets, run);

    /// <summary>
    /// Hands over an engine that may differ from the bench's own: these settings laid over the committed ones, and
    /// these toolsets. The viewer its photos open in comes with it.
    /// </summary>
    public static async Task RunEngineAsync(ScriptedModel model, Dictionary<string, string?> settings,
        IReadOnlyList<string> toolsets, Func<AgentEngine, PretendViewer, Task> run)
    {
        using var photos = new PretendPhotos();
        await RunHostAsync(model, settings, host => host.RunAgentAsync((context, _) =>
            run(context.Engines.GetOrCreate(toolsets), photos.Viewer)), photos: photos);
    }

    /// <summary>
    /// The person sits at the terminal's own chat: he writes, the model makes this one call, and this is the next line
    /// he types. Gives back what the chat wrote on its output, with the program's own notes to him where they came.
    /// </summary>
    public static Task<string> TypeAsync(EyeCall call, string typed)
    {
        var model = new ScriptedModel();
        model.AddReply(call.Written());
        return TypeAsync(model, "Go on.", typed);
    }

    /// <summary>
    /// The person sits at the terminal's own chat, with this model, types these lines one after another and leaves.
    /// Gives back what the chat wrote on its output, with the program's own notes to him where they came, and nothing
    /// else of the error stream, such as the log.
    /// </summary>
    public static Task<string> TypeAsync(ScriptedModel model, params IReadOnlyList<string> typed) =>
        TypeAsync(model, [], photos: null, typed);

    /// <summary>
    /// The same, with these settings laid over the committed ones, and his photos kept and opened here when there is a
    /// place for them.
    /// </summary>
    public static Task<string> TypeAsync(ScriptedModel model, Dictionary<string, string?> settings,
        PretendPhotos? photos, params IReadOnlyList<string> typed) =>
        TypeInTerminalAsync(model, hasNoMotors: false, settings, photos, typed);

    /// <summary>
    /// The same, with the agent the program makes for this kind of Eye, which must be the one running.
    /// </summary>
    public static Task<string> TypeOnAsync(ScriptedModel model, bool hasNoMotors,
        params IReadOnlyList<string> typed) => TypeInTerminalAsync(model, hasNoMotors, [], photos: null, typed);

    /// <summary>
    /// The same, beside an Eye whose health the test says and that has news for the chat's own lines.
    /// </summary>
    /// <param name="model">The model he talks to.</param>
    /// <param name="opening">The read of the Eye's health the chat opens with.</param>
    /// <param name="now">Reads it again, before each line that isn't the program's own.</param>
    /// <param name="before">What happens before he types a line, by that line, and where it hands in news.</param>
    /// <param name="typed">What he types.</param>
    public static Task<string> TypeBesideAsync(ScriptedModel model, HealthRead opening, Func<HealthRead> now,
        Action<string, Action<News>> before, params IReadOnlyList<string> typed) =>
        TypeInTerminalAsync(model, hasNoMotors: false, [], photos: null, typed,
            (opening, now, (line, lines) => before(line, lines.Tell)));

    /// <summary>
    /// The person sits at the terminal's own chat, and before he types a line the test may have the watchman say one
    /// that offers a photo.
    /// </summary>
    public static Task<string> TypeBesideOffersAsync(ScriptedModel model, Action<string, Action<string>> before,
        params IReadOnlyList<string> typed)
    {
        var unread = HealthRead.Unread(new TimeoutException());
        return TypeInTerminalAsync(model, hasNoMotors: false, [], photos: null, typed,
            (unread, () => unread, (line, lines) => before(line, words => Offer(lines, words))));

        static void Offer(ToldLines lines, string words)
        {
            var offer = new ShownOffer(Guid.NewGuid(), DateTimeOffset.UtcNow);
            lines.Say(words, offer);
        }
    }

    /// <summary>
    /// A chat at the terminal from its first line to his leaving it. As the program does, it puts its own look at each
    /// line over the reader only once the agent is made, since that brings a reader too.
    /// </summary>
    private static async Task<string> TypeInTerminalAsync(ScriptedModel model, bool hasNoMotors,
        Dictionary<string, string?> settings, PretendPhotos? photos, IReadOnlyList<string> typed,
        (HealthRead Opening, Func<HealthRead> Now, Action<string, ToldLines> Before)? beside = null)
    {
        var (input, output) = (Console.In, Console.Out);
        var shown = new StringWriter();
        // The Eye never changes here, unless the test says so.
        var never = HealthRead.Unread(new TimeoutException());
        var (eye, now, before) = beside ?? (never, () => never, (_, _) => { });
        ToldLines? told = null;
        try
        {
            Console.SetIn(new Typist([.. typed, "exit"], line => before(line, told!)));
            Console.SetOut(shown);
            await RunHostAsync(model, settings, async host =>
            {
                var chat = host.Services.GetRequiredService<ChatLines>();
                ShowLine show = text =>
                    chat.TryShow(text.Words, out var line) ? next => line.TryReplace(next.Words) : null;
                await using var lines = told = new ToldLines(LineLimits.Default, show,
                    NoticingSensors.MotionSensor | NoticingSensors.Radar, TimeProvider.System, NullLogger.Instance);
                using var looked = new TypedLines(Console.In, eye, () => Task.FromResult(now()), lines);
                Console.SetIn(looked);
                var models = AgentModels.From(host.Services.GetRequiredService<IConfiguration>(), prices: null);
                var look = ChatLook.Of(eye, models, picturesGoToTheAi: true);
                await host.RunCliAsync([], BenchComposition.Toolsets, "A pretend Eye.", look);
            }, photos: photos, notes: shown, hasNoMotors: hasNoMotors);
        }
        finally
        {
            Console.SetIn(input);
            Console.SetOut(output);
        }

        return shown.ToString();
    }

    /// <summary>
    /// Runs a host with this model and these settings laid over the committed ones, in a folder of its own that goes
    /// afterwards. Unless they are given here, the bench's own rule says what waits for a yes, the photos go with the
    /// folder, and what the program would tell the person is written nowhere. Unless it says so, the Eye has motors.
    /// </summary>
    private static async Task RunHostAsync(ScriptedModel model, Dictionary<string, string?> settings,
        Func<IHost, Task> run, IApprovalPolicy? policy = null, PretendPhotos? photos = null, TextWriter? notes = null,
        bool hasNoMotors = false)
    {
        using var itsOwn = photos is null ? new PretendPhotos() : null;
        var folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            await run(await ComposeAsync(folder, settings, model, policy, (photos ?? itsOwn)!,
                notes ?? TextWriter.Null, hasNoMotors));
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

    /// <summary>The person asks for a picture, and the model has one taken and shown to them.</summary>
    public Task<CallOutcome> ShowPhotoAsync()
    {
        _model.AddReply(PhotoCall.Written());
        return WriteAsync("take a picture");
    }

    /// <summary>
    /// The person asks what the camera sees, and the model has a new picture read. What the reader answers, when it is
    /// asked, is the model's next reply. Once it has read that it makes these calls, each in a reply of its own.
    /// </summary>
    public Task<CallOutcome> DescribeViewAsync(string readersAnswer, params IReadOnlyList<EyeCall> after)
    {
        _model.AddReply(ViewCall.Written());
        _model.AddWords(readersAnswer);
        foreach (var call in after)
            _model.AddReply(call.Written());
        return WriteAsync("what do you see?");
    }

    /// <summary>
    /// The person writes once, and the model makes these calls one after another, each as soon as it has read what the
    /// one before came to.
    /// </summary>
    public Task<CallOutcome> CallInTurnAsync(params IReadOnlyList<EyeCall> calls)
    {
        foreach (var call in calls)
            _model.AddReply(call.Written());
        return WriteAsync();
    }

    /// <summary>The person writes, and the model makes all of these calls in one reply.</summary>
    public Task<CallOutcome> CallTogetherAsync(params IReadOnlyList<EyeCall> calls) =>
        CallWrittenAsync(calls.Select(call => call.Written()));

    /// <summary>The person writes, and the model makes these calls in one reply, each to the tool it names.</summary>
    public Task<CallOutcome> CallWrittenAsync(params IEnumerable<FunctionCallContent> calls)
    {
        _model.AddReply(calls);
        return WriteAsync();
    }

    /// <summary>This line reaches the chat, and the model makes these calls in one reply.</summary>
    public Task<CallOutcome> SayAsync(string line, params IReadOnlyList<FunctionCallContent> calls)
    {
        if (calls.Count > 0) _model.AddReply(calls);
        return WriteAsync(line);
    }

    /// <summary>
    /// This line reaches the chat, and the person stops the turn once the model was asked and before its first word.
    /// </summary>
    public async Task StopAsync(string line)
    {
        using var stop = new CancellationTokenSource();
        _model.AddWords("Too late.", new TaskCompletionSource().Task);
        _messages++;
        var asked = _model.Requests.All.Count;
        var turn = ReadTurnAsync(_engine.StreamPromptAsync(_conversation, line, stop.Token));
        while (_model.Requests.All.Count == asked && !turn.IsCompleted)
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);

        await stop.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => turn);
    }

    /// <summary>The person gives this answer to every call that waits, and the chat goes on.</summary>
    public Task<CallOutcome> AnswerAsync(ApprovalChoice choice, CallOutcome waiting)
    {
        foreach (var asked in waiting.Asked)
            Answer(choice, asked);
        return GoOnAsync();
    }

    /// <summary>The chat goes on with the answers the person gave.</summary>
    public Task<CallOutcome> GoOnAsync() => ReadTurnAsync(_engine.StreamAnswersAsync(_conversation));

    /// <summary>The person answers this one call, and the chat waits for the rest.</summary>
    public void Answer(ApprovalChoice choice, AskedCall asked) =>
        Assert.That(SendAnswer(choice, asked), Is.EqualTo(ApprovalAnswerStatus.Recorded),
            $"The answer to {asked.Call}");

    /// <summary>The person answers this one call, and this is whether the framework took the answer.</summary>
    public ApprovalAnswerStatus SendAnswer(ApprovalChoice choice, AskedCall asked) =>
        _engine.AnswerApproval(_conversation, asked.RequestId, choice).Status;

    /// <summary>The person writes a line, which sets the model going.</summary>
    private Task<CallOutcome> WriteAsync(string line = "Go on.")
    {
        _messages++;
        return ReadTurnAsync(_engine.StreamPromptAsync(_conversation, line));
    }

    /// <summary>
    /// Follows a turn until it stops, under the number of the message it answers, and gives back what it came to. The
    /// chat goes on after an answer under the same number, as the terminal's does.
    /// </summary>
    private async Task<CallOutcome> ReadTurnAsync(IAsyncEnumerable<ChatResponseUpdate> turn)
    {
        using var message = UsageScope.Begin(session: _session, turn: _messages);
        _model.ForgetLastRead();

        List<AskedCall> asked = [];
        await foreach (var update in turn)
            asked.AddRange(update.Contents.OfType<ToolApprovalRequestContent>().Select(AskedCall.Of));
        return new CallOutcome(_model.LastRead, asked);
    }

    /// <summary>
    /// The host as the program makes it, on the committed settings and the test's own, never this machine's, with its
    /// logs and its working folder in the test's.
    /// </summary>
    private static async Task<IHost> ComposeAsync(string folder, Dictionary<string, string?> settings,
        ScriptedModel model, IApprovalPolicy? policy, PretendPhotos photos, TextWriter notes, bool hasNoMotors)
    {
        var workspace = Path.Combine(folder, "workspace");
        Directory.CreateDirectory(workspace);
        // The terminal's chat won't open in a folder without the settings file.
        File.Copy(BenchProgram.PathOf("appsettings.json"), Path.Combine(workspace, "appsettings.json"));
        var bare = new HostApplicationBuilderSettings
        {
            ContentRootPath = workspace,
            DisableDefaults = true
        };
        var builder = Host.CreateApplicationBuilder(bare);
        // The test's own go in first too, since its Eye may listen on another port than the committed one, and only
        // that Eye may be asked for its tools.
        builder.Configuration.AddJsonFile(BenchProgram.PathOf("appsettings.json")).AddInMemoryCollection(settings);

        var forThisTest = new Dictionary<string, string?>
        {
            ["Agent:WorkspaceRoot"] = workspace,
            ["Agent:LogDirectory"] = Path.Combine(folder, "logs"),
            ["Agent:PricesFile"] = BenchProgram.PathOf("prices.json"),
            // Blank, so no exchange rates are fetched from the network.
            ["Agent:RatesUrl"] = "",
            ["Llm:Profiles:anthropic:Provider"] = ScriptedProvider.ProviderName,
            // Both are on as committed. Here no photo goes anywhere and nothing is woken unless a test asks for it.
            [PictureConsent.Setting] = "false",
            [LookSwitch.Setting] = "false",
            // The scripted model is in this process, whatever address its profile holds.
            [PictureConsent.StayHere] = "false",
            [EyeTools.HashSettingFor(hasNoMotors)] =
                await AcceptAsync(builder.Configuration, hasNoMotors, PartsOf(settings))
        };
        // Every part, unless the test says which ones are missing.
        builder.Configuration.AddInMemoryCollection(EyeParts.EveryPartSettings)
            .AddInMemoryCollection(forThisTest).AddInMemoryCollection(settings);

        var picturesGoToTheAi = PictureConsent.IsGiven(builder.Configuration);
        var limits = ChatLimits.ReadFrom(builder.Configuration);
        var pack = BenchComposition.AddTo(builder, photos.Folder, photos.Viewer, () => notes, picturesGoToTheAi,
            limits, agent =>
            {
                agent.Provider(new ScriptedProvider(model));
                // The rule named last is the one that counts.
                if (policy is not null) agent.Approvals(policy);
            }, hasNoMotors, LookSwitch.IsOn(builder.Configuration), keeper: photos.Keeper);
        // Kept for a test that starts what the program starts beside its chat.
        builder.Services.AddSingleton(pack);
        return builder.Build();
    }

    /// <summary>Accepts the tools the chat will have, as the running Eye words them now, as a person would.</summary>
    private static Task<string> AcceptAsync(IConfiguration settings, bool hasNoMotors, EyeParts parts)
    {
        var eye = BenchComposition.FindAddressToAsk(settings);

        Assert.That(eye, Is.Not.Null,
            $"The committed settings give no address for the server {BenchComposition.Eye}.");
        return PretendEye.HashOfAsync(eye!, EyeTools.FindNames(settings, hasNoMotors, parts));
    }

    /// <summary>The parts a chat with these settings of the test's has: every part but those they say no to.</summary>
    private static EyeParts PartsOf(Dictionary<string, string?> settings) => EyeParts.ReadFrom(
        new ConfigurationBuilder().AddInMemoryCollection(EyeParts.EveryPartSettings)
            .AddInMemoryCollection(settings).Build());

    /// <summary>Someone who types these lines, and before each of whom something may happen.</summary>
    private sealed class Typist(IReadOnlyList<string> lines, Action<string> before) : TextReader
    {
        private int _typed;

        /// <inheritdoc />
        public override string? ReadLine()
        {
            if (_typed == lines.Count) return null;
            var line = lines[_typed++];
            before(line);
            return line;
        }
    }
}
