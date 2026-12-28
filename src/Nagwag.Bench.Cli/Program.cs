using LouisAgent.Abstractions.Messages;
using LouisAgent.Cli;
using LouisAgent.Cli.Lines;
using LouisAgent.Core.Agent.Toolsets;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Listening;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Noticing;

// Usage: dotnet run [-- "one question"], from this folder, which holds the settings. With no question it opens a chat.
// The chat asks its first argument alone, so words without quotes would lose all but one.
if (args.Length > 1) return Stop(MessageText.Format(BenchUserText.QuestionNotQuoted));

// Opened before anything is looked for, so a start that stops for a missing key still clears the photos left behind.
// The variable is read here, since .NET's own call asks Windows first, and a test couldn't point it elsewhere. A single
// question ends while its photo is still opening, so that one stays.
using var photos = PhotoFolder.Open(Environment.GetEnvironmentVariable("LOCALAPPDATA"),
    leavesItsPhotos: SingleQuestion.IsIn(args), TimeProvider.System);

// The builder gets no arguments: they are what the person asks, never the program's settings.
HostApplicationBuilder builder;
ChatLimits limits;
try
{
    // Read here and handed on: a file changed while the Eye is asked how it is can then never end the chat in a crash.
    builder = BenchHost.CreateBuilder(out limits);
}
catch (DamagedSettingsException damaged)
{
    return Stop(damaged.Message);
}

if (FindWhatIsMissing(builder) is { } missing) return Stop(missing);

// Which Eye this is, shown to the person before the first question, and whether it can turn, which says what tools the
// agent may have. It is read before the agent is made, so only at an address that is safe to ask. The agent never
// sees the health, but is told in our own words when the Eye can't turn.
var eye = BenchComposition.FindAddressToAsk(builder.Configuration);
var opening = await EyeHealthReader.ReadAsync(eye, limits.Health);

try
{
    // Read once, so what the person is told below is what the agent was made with.
    var picturesGoToClaude = PictureConsent.IsGiven(builder.Configuration);
    var eventPhotos = EventPhotoSwitch.ReadFrom(builder.Configuration);
    var parts = EyeParts.ReadFrom(builder.Configuration);
    // Only a chat listens, and only to sensors that are there, so nothing else could ever wake the AI.
    var wakes = LookSwitch.IsOn(builder.Configuration) && !SingleQuestion.IsIn(args) &&
                parts.Sensors is not NoticingSensors.None;
    // The console's error stream is looked up at each note, since the chat may have put its own in place by then.
    var pack = BenchComposition.AddTo(builder, photos, new WindowsPhotoViewer(), () => Console.Error,
        picturesGoToClaude, limits, hasNoMotors: opening.HasNoMotors, wakes: wakes);
    var supervised = wakes ? new SupervisedTry(TimeProvider.System) : null;
    pack.SupervisedTry = supervised;

    // Where a line of the program's own goes while the chat is open, above what the person is typing.
    var host = builder.Build();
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
                OpeningDetail.Write(opening, AgentLogging.For<ChatListening>());
                listening.Start();
            }
        };
    Console.SetIn(lines);
    var waking = wakes
        ? new WakingHoles(BenchComposition.FindModelName(builder.Configuration))
        : null;
    var said = ChatOpening.Describe(opening, picturesGoToClaude, eventPhotos, parts, waking);
    if (supervised is null)
        await host.RunCliAsync(args, BenchComposition.Toolsets, said, ChatLook.Of(opening));
    else
    {
        said = $"{said}\n{MessageText.Format(AwakeUserText.TryBegins)}";
        if (await supervised.RunAsync(() =>
                host.RunCliAsync(args, BenchComposition.Toolsets, said, ChatLook.Of(opening))))
        {
            Stop(MessageText.Format(AwakeUserText.TryIsOver));
            return 0;
        }
    }

    if (!lines.HasEnded) return 0;

    // An Eye that could be read at the opening had its last line in the chat already.
    return Stop(opening.Health is null
        ? MessageText.Format(BenchUserText.AnotherEye)
        : MessageText.Format(TypedUserText.ChatIsOver));
}
// The Eye doesn't answer, or its tools aren't the ones a person accepted. Any other failure is left to show itself.
catch (ToolsetException refused)
{
    var notReady = EyeNotReadyHoles.Of(refused, EyeTools.MovingHashSetting,
        EyeTools.HashSettingFor(opening.HasNoMotors));
    return Stop(MessageText.Format(BenchUserText.EyeNotReady, notReady));
}

// What the program can't start without, once its settings can be read: a model, and that model's key.
static string? FindWhatIsMissing(HostApplicationBuilder builder)
{
    if (!BenchComposition.HasModel(builder.Configuration)) return MessageText.Format(BenchUserText.NoModelChosen);
    if (BenchComposition.FindMissingKey(builder.Configuration) is not { } setting) return null;
    var noKey = new NoModelKeyHoles(setting);
    return MessageText.Format(BenchUserText.NoModelKey, noKey);
}

// Tells the person why the program ends, a line apart from the log, and gives the exit code of a run that failed.
static int Stop(string why)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine(why);
    return 1;
}
