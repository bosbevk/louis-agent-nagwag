using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Cli;
using LouisAgent.Cli.Lines;
using LouisAgent.Core.Agent.Toolsets;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Launching;
using Nagwag.Bench.Cli.Listening;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Bench.Cli.Messages.Holes.Reaching;
using Nagwag.Bench.Cli.Messages.LinesLog;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Reaching;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Accepting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Noticing;

// Usage: Nagwag.Bench.Cli ["one question"], or dotnet run from this folder. With no question it opens a chat.
ConsoleWindow.Name(MessageText.Format(BenchUserText.ChatName));

// The chat asks its first argument alone, so words without quotes would lose all but one.
if (args.Length > 1) return Stop(MessageText.Format(BenchUserText.QuestionNotQuoted));

// Opened before anything is looked for, so a start that stops for a missing key still clears the photos left behind.
// The variable is read here, since .NET's own call asks Windows first, and a test couldn't point it elsewhere. A single
// question ends while its photo is still opening, so that one stays.
using var photos = PhotoFolder.Open(Environment.GetEnvironmentVariable("LOCALAPPDATA"),
    leavesItsPhotos: SingleQuestion.IsIn(args), TimeProvider.System);

QuietConsole.KeepIfPublished(ProgramFolder.Find(AppContext.BaseDirectory));

// The builder gets no arguments: they are what the person asks, never the program's settings.
HostApplicationBuilder builder;
ChatLimits limits;
EyeLineOptions lineTo;
try
{
    // Read here and handed on: a file changed while the Eye is asked how it is can then never end the chat in a crash.
    // The settings are the program's own, from its folder, wherever it was started from.
    builder = BenchHost.CreateBuilder(out limits, ProgramFolder.BuilderSettings(AppContext.BaseDirectory));
    lineTo = EyeLineOptions.ReadFrom(builder.Configuration);
}
catch (DamagedSettingsException damaged)
{
    return Stop(damaged.Message);
}

ProgramFolder.PlaceLogs(builder.Configuration, builder.Environment.ContentRootPath,
    Environment.GetEnvironmentVariable("LOCALAPPDATA"));
ProgramFolder.PlacePaths(builder.Configuration, builder.Environment.ContentRootPath);
if (FindWhatIsMissing(builder) is { } missing) return Stop(missing);

// Which Eye this is, shown to the person before the first question, and whether it can turn, which says what tools the
// agent may have. It is read before the agent is made, so only at an address that is safe to ask. The agent never
// sees the health, but is told in our own words when the Eye can't turn.
var eye = BenchComposition.FindAddressToAsk(builder.Configuration);

// With nothing answering there, the program opens the line to the Eye itself, and ends it as it ends.
await using var line = EyeLine.ForThisComputer(eye, lineTo);
Tell(await line.OpenAsync(), lineTo);
var opening = await EyeHealthReader.ReadOpeningAsync(eye, limits.Health);
// Without its health nobody knows which tools it has.
if (ChatOpening.FindWhyNoStart(eye, opening) is { } silent) return Stop(silent);

// Whose yes the Eye got. The refusal of one that got neither is said in one sentence and logged whole.
EyeYes? yes = null;
ILogger? log = null;
try
{
    // Read once, so what the person is told below is what the agent was made with.
    var picturesGoToTheAi = PictureConsent.IsGiven(builder.Configuration);
    var eventPhotos = EventPhotoSwitch.ReadFrom(builder.Configuration);
    var parts = EyeParts.ReadFrom(builder.Configuration);
    // An Eye gets a yes from the person's own hash or from the release's list, and from nothing else.
    if (eye is not null)
    {
        var answering = opening.Health is null ? null : eye;
        yes = await ShippedYes.LayAsync(builder.Configuration, opening.HasNoMotors,
            AcceptedEyes.ReadFrom(builder.Environment.ContentRootPath),
            () => ShippedYes.ReadHashAsync(answering, builder.Configuration, opening.HasNoMotors, parts));
    }

    // Only a chat listens, and only to sensors that are there, so nothing else could ever wake the AI.
    var wakes = LookSwitch.IsOn(builder.Configuration) && !SingleQuestion.IsIn(args) &&
                parts.Sensors is not NoticingSensors.None;
    // The console's error stream is looked up at each note, since the chat may have put its own in place by then.
    var pack = BenchComposition.AddTo(builder, photos, new WindowsPhotoViewer(), () => Console.Error,
        picturesGoToTheAi, limits, hasNoMotors: opening.HasNoMotors, wakes: wakes);

    // Where a line of the program's own goes while the chat is open, above what the person is typing.
    var host = builder.Build();
    // What ssh wrote goes to the log as soon as there is one, so a start that stops still has it.
    var logs = host.Services.GetRequiredService<ILoggerFactory>();
    log = logs.CreateLogger<AcceptedEyes>();
    line.Report(logs.CreateLogger<EyeLine>());
    var shown = host.Services.GetRequiredService<ChatLines>();
    ShowLine show = text => shown.TryShow(text, out var line) ? line.TryReplace : null;

    // The chat reads what a person types from the console, so each line passes here first. The first one it waits for
    // also starts the listening to the Eye's sensors, which ends with the chat. Ours is put over the reader the agent
    // brought with it, which keeps a half-typed line whole when one of the program's comes.
    var pause = new ChatPause();
    await using var listening =
        new ChatListening(pack, opening, eventPhotos.IsOn, limits, parts.Sensors, show, args)
        {
            Awake = wakes ? BenchComposition.MakeAwakeAgent(host.Services, pack, limits) : null,
            Pause = pause
        };
    using var lines =
        new TypedLines(Console.In, opening, () => EyeHealthReader.ReadAsync(eye, limits.Health), listening)
        {
            Pause = pause,
            // The chat is open by now, and so is its log file.
            WhenFirstAsked = () =>
            {
                var rest = ChatOpening.DescribeRest(opening, eventPhotos, parts);
                OpeningDetail.Write(opening, rest, AgentLogging.For<ChatListening>());
                yes?.WriteTo(AgentLogging.For<AcceptedEyes>(), EyeTools.HashSettingFor(opening.HasNoMotors));
                listening.Start();
                line.Keep();
            }
        };
    Console.SetIn(lines);
    var said = ChatOpening.Describe(opening, picturesGoToTheAi, eventPhotos, parts,
        BenchComposition.FindReader(builder.Configuration), wakes, PictureConsent.HasOldName(builder.Configuration));
    await host.RunCliAsync(args, BenchComposition.Toolsets, said, ChatLook.Of(opening));
    if (!lines.HasEnded) return 0;

    // An Eye that could be read at the opening had its last line in the chat already.
    return Stop(opening.Health is null
        ? MessageText.Format(BenchUserText.AnotherEye)
        : MessageText.Format(TypedUserText.ChatIsOver));
}
// The Eye doesn't answer, or its tools aren't the ones a person accepted. Any other failure is left to show itself.
catch (ToolsetException refused)
{
    if (yes is { By: YesGiver.Neither, Hash: { } unknown })
    {
        log?.Log(LogLevel.Information, LinesLogMessage.UnknownEye, new UnknownEyeHoles(unknown, refused.Message));
        return Stop(MessageText.Format(BenchUserText.UnknownEye));
    }

    var notReady = EyeNotReadyHoles.Of(refused, EyeTools.MovingHashSetting,
        EyeTools.HashSettingFor(opening.HasNoMotors));
    return Stop(MessageText.Format(BenchUserText.EyeNotReady, notReady));
}

// What the program can't start without, once its settings can be read: a model, and that model's key.
static string? FindWhatIsMissing(HostApplicationBuilder builder)
{
    if (!BenchComposition.HasModel(builder.Configuration)) return MessageText.Format(SettingUserText.NoModelChosen);
    if (BenchComposition.FindMissingKey(builder.Configuration) is not { } setting) return null;
    var noKey = new NoModelKeyHoles(setting);
    return MessageText.Format(SettingUserText.NoModelKey, noKey);
}

// Says how the line to the Eye came out. Nothing is said of one that wasn't wanted or was there already.
static void Tell(LineOutcome outcome, EyeLineOptions to)
{
    var host = new EyeHostHoles(to.Host);
    var login = new EyeLoginHoles(to.Account, to.Host);
    if (outcome == LineOutcome.Opened) Console.WriteLine(MessageText.Format(BenchUserText.LineOpened, host));

    var why = outcome switch
    {
        LineOutcome.NoSsh => MessageText.Format(BenchUserText.LineNoSsh),
        LineOutcome.KeyRefused => MessageText.Format(BenchUserText.LineKeyRefused, login),
        LineOutcome.HostKeyUnknown => MessageText.Format(BenchUserText.LineHostKeyUnknown, login),
        LineOutcome.PortTaken => MessageText.Format(BenchUserText.LinePortTaken),
        LineOutcome.NotReached => MessageText.Format(BenchUserText.LineNotReached, host),
        _ => null
    };
    if (why is not null) Console.Error.WriteLine(why);
}

// Tells the person why the program ends, a line apart from the log, and gives the exit code of a run that failed.
static int Stop(string why)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine(why);
    ConsoleWindow.HoldForItsLastWords();
    return 1;
}
