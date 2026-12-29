using System.Diagnostics;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Typed;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Listening;

/// <summary>
/// The lines the real program says by itself, from a sensor of the pretend Eye to the screen. That screen is a plain
/// one here, which keeps a line until the chat next writes, so an empty line is typed to have it shown.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class LinesInTheChatTests
{
    private const string RadarLine = "The radar noticed something.";
    private const string BothLine = "The motion sensor and the radar noticed something.";

    /// <summary>Longer than a line needs from the log, which has it last but one, to the screen.</summary>
    private static readonly TimeSpan OnItsWay = TimeSpan.FromSeconds(1);

    private ChatProgram _chat = null!;
    private StandInModel _model = null!;

    /// <summary>The program, in an empty folder of the test's own, and what answers in the AI's place.</summary>
    [SetUp]
    public async Task MakeTheProgramReadyAsync() =>
        (_chat, _model) = (new ChatProgram(), await StandInModel.StartAsync());

    /// <summary>Both go once the test is done.</summary>
    [TearDown]
    public async Task RemoveBothAsync()
    {
        await _model.DisposeAsync();
        _chat.Dispose();
    }

    /// <summary>
    /// A movement in the middle of a sentence leaves that sentence whole. The AI is asked once, for the sentence, and
    /// hears nothing of the movement.
    /// </summary>
    [Test]
    public async Task ALine_WithHalfASentenceTyped_LeavesItWhole()
    {
        await using var eye = await PretendEye.StartAsync();

        var written = await RunToItsEndAsync(await PrepareAsync(), exitCode: 0, async input =>
        {
            await PassAsksAsync(eye, 2);
            await input.WriteAsync("take a pho");
            await input.FlushAsync();
            eye.Presence.Sense(Seen(motion: false, radar: true));
            await LogAsync("by the radar.");
            await input.WriteLineAsync("to");
            await input.FlushAsync();
            await UntilAsync(() => _model.Bodies.Count == 1, "The sentence at the AI");
            await input.WriteLineAsync("exit");
        });

        Assert.Multiple(() =>
        {
            Assert.That(written.Split(RadarLine), Has.Length.EqualTo(2), written);
            Assert.That(_model.Requests, Is.EqualTo(1));
            Assert.That(_model.Bodies.Single(), Does.Contain("\"take a photo\"").And.Not.Contain("noticed something."));
        });
    }

    /// <summary>
    /// An Eye that goes away and comes back is a line each, with nobody asking, and what it notices then has its line
    /// again.
    /// </summary>
    [Test]
    public async Task TheEyeAwayAndBack_IsALineEach_AndTheListeningGoesOn()
    {
        await using var first = await PretendEye.StartAsync();

        var written = await RunToItsEndAsync(await PrepareAsync(), exitCode: 0, async input =>
        {
            await PassAsksAsync(first, 2);
            await first.DisposeAsync();
            await LogAsync("No reading of ");
            await ShowAsync(input);

            await using var back = await PretendEye.StartAsync();
            await LogAsync("The Eye answers again");
            await ShowAsync(input);

            await PassAsksAsync(back, 2);
            back.Presence.Sense(Seen(motion: true, radar: true));
            await LogAsync("The Eye noticed something");
            await ShowAsync(input);
            await input.WriteLineAsync("exit");
        });

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Match(
                @"I can't reach the Eye\. I'm trying again\. Since \d\d:\d\d:\d\d I may miss something\.(?s:.*)" +
                $@"The Eye is back\.(?s:.*)\d\d:\d\d:\d\d {BothLine.Replace(".", @"\.")}"));
            Assert.That(written.Split("I can't reach the Eye"), Has.Length.EqualTo(2), written);
            Assert.That(_model.Requests, Is.Zero);
        });
    }

    /// <summary>
    /// What is noticed between quiet and listen is in the log and never on the screen, also not afterwards. The next
    /// movement has its line again.
    /// </summary>
    [Test]
    public async Task BetweenQuietAndListen_AMovementIsInTheLogAlone()
    {
        await using var eye = await PretendEye.StartAsync();

        var written = await RunToItsEndAsync(await PrepareAsync(), exitCode: 0, async input =>
        {
            await PassAsksAsync(eye, 2);
            await input.WriteLineAsync("quiet");
            await input.FlushAsync();
            await Task.Delay(OnItsWay);
            eye.Presence.Sense(Seen(motion: true, radar: false));
            await LogAsync("by the motion sensor.");
            await input.WriteLineAsync("listen");
            await input.FlushAsync();

            // Long enough for the radar's yes to be a movement of its own, and not to join the one before.
            await PassAsksAsync(eye, 5);
            eye.Presence.Sense(Seen(motion: false, radar: true));
            await LogAsync("by the radar.");
            await ShowAsync(input);
            await input.WriteLineAsync("exit");
        });

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("Quiet now: ").And.Contain("Listening again."));
            Assert.That(written.Split('\n').Where(line => line.Contains("noticed")),
                Has.One.Items.And.All.Contains(RadarLine));
            Assert.That(_model.Requests, Is.Zero);
        });
    }

    /// <summary>The other sensor of a movement already on the screen is said to notice it too, once.</summary>
    [Test]
    public async Task TheSecondSensorOfAMovement_IsSaidToNoticeItToo()
    {
        await using var eye = await PretendEye.StartAsync();

        var written = await RunToItsEndAsync(await PrepareAsync(), exitCode: 0, async input =>
        {
            await PassAsksAsync(eye, 2);
            eye.Presence.Sense(Seen(motion: true, radar: false));
            await LogAsync("by the motion sensor.");
            // The first line has to be on the screen, and the radar has three seconds to join the movement.
            await Task.Delay(OnItsWay);
            await input.WriteLineAsync();
            await input.FlushAsync();
            eye.Presence.Sense(Seen(motion: true, radar: true));
            await LogAsync("by the radar too.");
            await ShowAsync(input);
            await input.WriteLineAsync("exit");
        });

        Assert.That(written.Split("The radar notices it too."), Has.Length.EqualTo(2), written);
    }

    /// <summary>The program for the Eye that runs, with its tools accepted and the stand-in for its AI.</summary>
    private async Task<ProcessStartInfo> PrepareAsync() =>
        _chat.PrepareForTheEye((EyeTools.MovingHashSetting, await HashOfAsync(hasNoMotors: false)),
            ("Llm:Profiles:anthropic:Endpoint", _model.Address));

    /// <summary>Waits until the log has this, which a line on its way to the screen comes just before.</summary>
    private Task LogAsync(string words) => UntilAsync(() => _chat.ReadLog().Contains(words), $"\"{words}\" in the log");

    /// <summary>Has the plain screen write what it kept.</summary>
    private static async Task ShowAsync(TextWriter input)
    {
        await Task.Delay(OnItsWay);
        await input.WriteLineAsync();
        await input.FlushAsync();
        await Task.Delay(OnItsWay);
    }

    /// <summary>A reading with a yes or a no of each sensor.</summary>
    private static PresenceReading Seen(bool motion, bool radar) =>
        new(new RadarReading(radar, radar ? 4 : 0), new HeatReading(motion));
}
