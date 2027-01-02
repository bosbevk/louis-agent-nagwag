using LouisAgent.Abstractions.Messages;
using LouisAgent.Cli;
using LouisAgent.Cli.Lines;
using LouisAgent.Core.Agent.Toolsets;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Bar;
using Nagwag.Bench.Cli.Launching;
using Nagwag.Bench.Cli.Launching.Alone;
using Nagwag.Bench.Cli.Listening;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Messages.Holes.Opening;
using Nagwag.Bench.Cli.Messages.Holes.Reaching;
using Nagwag.Bench.Cli.Messages.Holes.Recording;
using Nagwag.Bench.Cli.Messages.LinesLog;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Bench.Cli.Photos.Recording;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Reaching;
using Nagwag.Bench.Cli.Reaching.Waiting;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Accepting;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;
using Nagwag.Bench.Cli.Starting.Sections.Waking;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Bench.Cli.Versioning;
using Nagwag.Bench.Cli.Warming;
using Nagwag.Bench.Cli.Warming.Waiting;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;

// Usage: Nagwag.Bench.Cli [--settings <file>] ["one question"], or dotnet run from this folder. With no question it
// opens a chat.
ConsoleWindow.Name(MessageText.Format(BenchUserText.ChatName));

if (!SettingsFile.TryTake(args, out var laid, out args))
    return Stop(MessageText.Format(SettingUserText.SettingsFileNotNamed));
// The chat asks its first argument alone, so words without quotes would lose all but one.
if (!WatchTestArguments.TryTake(args, out var testFolder, out args))
    return Stop(MessageText.Format(BenchUserText.TestRecordingUsage));
if (args.Length > 1) return Stop(MessageText.Format(BenchUserText.QuestionNotQuoted));

// From here on a failure nobody else catches is said in one sentence, and logged whole where the logs are by then.
var logFolder = Path.Combine(AppContext.BaseDirectory, "logs");
ChatTerminal? open = null;
LastCatch.Listen(() => logFolder, () => open?.HideLastRow());

// Opened before anything is looked for, so a start that stops for a missing key still clears the photos left behind.
// The variable is read here, since .NET's own call asks Windows first, and a test couldn't point it elsewhere. A single
// question ends while its photo is still opening, so that one stays.
using var photos = PhotoFolder.Open(Environment.GetEnvironmentVariable("LOCALAPPDATA"),
    leavesItsPhotos: SingleQuestion.IsIn(args), TimeProvider.System);

QuietConsole.KeepIfPublished(ProgramFolder.Find(AppContext.BaseDirectory));

// Before any web client is made: a model or a price table on this computer is asked straight, by no proxy.
LoopbackBypassProxy.Use();

// The builder gets no arguments: they are what the person asks, never the program's settings.
HostApplicationBuilder builder;
ChatLimits limits;
EyeLineOptions lineTo;
try
{
    // Read here and handed on: a file changed while the Eye is asked how it is can then never end the chat in a crash.
    // The settings are the program's own, from its folder, wherever it was started from.
    builder = BenchHost.CreateBuilder(out limits, ProgramFolder.BuilderSettings(AppContext.BaseDirectory), laid);
    lineTo = EyeLineOptions.ReadFrom(builder.Configuration);
}
catch (DamagedSettingsException damaged)
{
    return Stop(damaged.Message);
}

ProgramFolder.PlaceLogs(builder.Configuration, builder.Environment.ContentRootPath,
    Environment.GetEnvironmentVariable("LOCALAPPDATA"));
ProgramFolder.PlacePaths(builder.Configuration, builder.Environment.ContentRootPath);
logFolder = builder.Configuration["Agent:LogDirectory"] is { Length: > 0 } set ? set : logFolder;
if (BenchComposition.FindWhyNoModel(builder.Configuration) is { } missing) return Stop(missing);
// Before the window is named for the pair, so its title never names a model that isn't the one that runs.
if (await ModelServers.FindWrongAsync(builder.Configuration) is { } notRunning) return Stop(notRunning);
if (laid is not null) ConsoleWindow.Name(AgentModels.NameWindow(builder.Configuration));

// Which Eye this is, shown to the person before the first question, and whether it can turn, which says what tools the
// agent may have. It is read before the agent is made, so only at an address that is safe to ask. The agent never
// sees the health, but is told in our own words when the Eye can't turn.
var eye = BenchComposition.FindAddressToAsk(builder.Configuration);

// Two windows would each have the Eye take its photos and a model read them, and tell everything twice. A single
// question watches nothing, so it may be asked beside one.
using var only = eye is null || SingleQuestion.IsIn(args)
    ? null
    : OnlyWindow.Take(Environment.GetEnvironmentVariable("LOCALAPPDATA"), eye);
if (only is { IsSecond: true }) return Stop(MessageText.Format(BenchUserText.OpenInAnotherWindow));

// With nothing answering there, the program opens the line to the Eye itself, and ends it as it ends. Somebody at the
// keyboard with no question typed yet waits for an Eye that isn't on, and stops waiting with Ctrl+C.
await using var line = EyeLine.ForThisComputer(eye, lineTo);
if (await ChatStart.WaitForEyeAsync(line, lineTo, () => EyeHealthReader.ReadOpeningAsync(eye, limits.Health),
        keepsTrying: !SingleQuestion.IsIn(args) && !Console.IsInputRedirected) is not { } arrival) return 1;
if (arrival.Opening is not { } opening) return Stop(ChatOpening.DescribeDeadLine(arrival.Line, lineTo));
// Without its health nobody knows which tools it has. What failed is for the log, which the chat hasn't opened yet, so
// it is written there as a crash is, and the person reads only what to do.
if (ChatOpening.FindWhyNoStart(eye, opening) is { } silent)
{
    var unread = new PretendPartsUnreadHoles(opening.Failure!);
    LastCatch.Write("start", MessageText.Format(LinesLogMessage.NoAnswerAtStart, unread), logFolder);
    return Stop(silent);
}

if (arrival.HasOpenedTheLine)
{
    var reached = new EyeHostHoles(lineTo.Host);
    Console.WriteLine(MessageText.Format(BenchUserText.LineOpened, reached));
}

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
    // Read as the framework will read it, for a line that says whose cost can't be counted. A single question shows no
    // such line, so for one no price is looked for.
    var core = CoreSettingsBinding.From(builder.Configuration);
    var prices = SingleQuestion.IsIn(args) ? null : await ChosenModel.FindPricesAsync(core.Agent, core.Limits.Host);
    var models = AgentModels.From(builder.Configuration, prices);
    var stamp = BuildStampReader.ReadOwn();
    await using var test = WatchTestRecording.Start(testFolder, stamp, models.Looking.Name);
    if (test is not null)
    {
        var destination = new TestRecordingOnHoles(test.Folder);
        Console.Error.WriteLine(MessageText.Format(BenchUserText.TestRecordingOn, destination));
    }
    else if (testFolder is not null)
    {
        Console.Error.WriteLine(MessageText.Format(BenchUserText.TestRecordingUnavailable));
    }

    // What the watch looks at goes in it, and what a person asks for, in a single question too. Each start clears it.
    await using var kept = new KeptPhotos(KeptPhotosOptions.ReadFrom(builder.Configuration),
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        (models.Looking.Name, models.Manager.Name), TimeProvider.System);
    await using var finder = PersonFinder.For(builder);

    // Whether every question so far got an answer, which a script that asks a single one goes by.
    var isAnswered = true;
    // The console's error stream is looked up at each note, since the chat may have put its own in place by then.
    var pack = BenchComposition.AddTo(builder, photos, new WindowsPhotoViewer(), () => Console.Error,
        picturesGoToTheAi, limits, hasNoMotors: opening.HasNoMotors, wakes: wakes, spotter: finder.Fitted,
        canNotice: WorkingSensors.Of(opening, parts).CanNotice, recordTestRead: test is null ? null : test.Record,
        keeper: kept, whenUnreached: () => isAnswered = false);

    // Where a line of the program's own goes while the chat is open, above what the person is typing.
    var host = builder.Build();
    // What ssh wrote goes to the log as soon as there is one, so a start that stops still has it.
    var logs = host.Services.GetRequiredService<ILoggerFactory>();
    log = logs.CreateLogger<AcceptedEyes>();
    // Which version runs, so two windows can be told apart: in the log now, and on the card the chat opens with.
    VersionLine.WriteTo(logs.CreateLogger(typeof(VersionLine)), stamp, TimeProvider.System);
    line.Report(logs.CreateLogger<EyeLine>());
    pack.Report(logs.CreateLogger<EyePhotographer>());
    // Before the chat opens and the sensors are heard, so the first visitor is looked for too.
    var started = await FinderWait.AtConsoleAsync(finder, pack, logs.CreateLogger<PersonFinder>());
    if (started is FinderStart.Left) return 0;
    using var terminal = SingleQuestion.IsIn(args) ? null : ChatTerminal.Open();
    open = terminal;
    var shown = host.Services.GetRequiredService<ChatLines>();
    ShowLine show = terminal?.ShowIn(shown) ?? (_ => null);

    // The chat reads what a person types from the console, so each line passes here first. The first one it waits for
    // also starts the listening to the Eye's sensors, which ends with the chat. Ours is put over the reader the agent
    // brought with it, which keeps a half-typed line whole when one of the program's comes.
    await using var listening =
        new ChatListening(pack, opening, eventPhotos.IsOn, limits, parts.Sensors, show, args)
        { Awake = wakes ? BenchComposition.MakeAwakeAgent(host.Services, pack, limits) : null };
    // A single question is over before a model loaded ahead of it would be of any use, so it asks for none.
    await using var warming = new ChosenModelWarming(host.Services,
        SingleQuestion.IsIn(args) ? [] : AgentModels.FindProfiles(builder.Configuration));
    // What the chat cost so far and how its photos fared, on the window's last row. It only tells, and stops nothing.
    await using var bar = BottomBar.For(host.Services, text => terminal?.TrySetLastRow(text) ?? false,
        new WatchPhotoCount(() => pack.PhotoCount));
    using var lines =
        new TypedLines(Console.In, opening, () => EyeHealthReader.ReadAsync(eye, limits.Health), listening)
        {
            Answers = terminal?.Answers,
            // The chat is open by now, and so is its log file.
            WhenFirstAsked = () =>
            {
                var rest = ChatOpening.DescribeRest(opening, eventPhotos, parts,
                    PictureConsent.HasOldName(builder.Configuration));
                OpeningDetail.Write(opening, rest, AgentLogging.For<ChatListening>());
                yes?.WriteTo(AgentLogging.For<AcceptedEyes>(), EyeTools.HashSettingFor(opening.HasNoMotors));
                listening.Start();
                finder.SayIn(listening.SayBeside);
                kept.Say = listening.SayBeside;
                // Before the warming, whose requests count too.
                bar.Start();
                warming.Start();
                line.Keep();
            }
        };
    Console.SetIn(lines);
    var said = ChatOpening.Describe(opening, picturesGoToTheAi, eventPhotos, parts, models, wakes,
        ConsoleWindow.IsPlain(), AwakeOptions.FindOldLimits(builder.Configuration));
    if (!SingleQuestion.IsIn(args)) said = ChatTerminal.Fit($"{said}\n{kept.Describe()}");
    var look = ChatLook.Of(opening, models, picturesGoToTheAi,
        started is FinderStart.NotNeeded ? null : started is FinderStart.Works) with
    {
        Version = VersionLine.Of(stamp, TimeProvider.System)
    };
    await host.RunCliAsync(args, BenchComposition.Toolsets, said, look);
    // Gone before any last words, which the screen gets past the chat.
    await bar.DisposeAsync();
    if (!lines.HasEnded) return isAnswered || !SingleQuestion.IsIn(args) ? 0 : 1;

    // An Eye that could be read at the opening had its last line in the chat already.
    return Stop(opening.Health is null
        ? MessageText.Format(BenchUserText.AnotherEye)
        : MessageText.Format(TypedUserText.ChatIsOver));
}
// The Eye doesn't answer, or its tools aren't the ones a person accepted. Any other failure is the last catch's.
catch (ToolsetException refused)
{
    return Stop(RefusedEye.Describe(refused, yes, opening.HasNoMotors, log));
}

// Tells the person why the program ends, a line apart from the log, and gives the exit code of a run that failed.
static int Stop(string why)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine(why);
    ConsoleWindow.HoldForItsLastWords();
    return 1;
}
