using System.Diagnostics;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Typed;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Listening;

/// <summary>
/// Which of the bench's programs listens to the Eye's sensors: a person's chat does, and tells the person and its log.
/// A single question and the evals don't, so nobody but the model asks the Eye while they run.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ChatListeningTests
{
    private const string SomethingNoticed = "The Eye noticed something at ";

    private static readonly string Presence = DeviceTool.MotionGetPresence.Wire();
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>Longer than five asks of a listener take.</summary>
    private static readonly TimeSpan LongEnough = TimeSpan.FromSeconds(5);

    private ChatProgram _chat = null!;

    /// <summary>The program, in an empty folder of the test's own.</summary>
    [SetUp]
    public void MakeTheProgramReady() => _chat = new ChatProgram();

    /// <summary>The folder goes once the test is done, with any logs in it.</summary>
    [TearDown]
    public void RemoveItsFolder() => _chat.Dispose();

    /// <summary>
    /// The real program, with nobody typing: what the motion sensor notices is a line of its log and one on the screen,
    /// and no AI is asked. Then the chat ends within three seconds, though an ask of it hangs at the Eye.
    /// </summary>
    [Test]
    public async Task TheRealProgram_SaysWhoNoticed_AndAsksNoAi()
    {
        await using var eye = await PretendEye.StartAsync();
        await using var model = await StandInModel.StartAsync();
        var start = _chat.PrepareForTheEye((EyeTools.MovingHashSetting, await HashOfAsync(hasNoMotors: false)),
            ("Llm:Profiles:anthropic:Endpoint", model.Address));
        var typed = 0L;

        var written = await RunToItsEndAsync(start, exitCode: 0, async input =>
        {
            await UntilAsync(() => eye.Calls.CountOf(Presence) >= 2, "An ask of the sensors");
            eye.Presence.Sense(new PresenceReading(new RadarReading(false, 0), new HeatReading(true)));
            await UntilAsync(() => ReadLog().Contains(SomethingNoticed), "The line in the log");
            eye.Calls.Hold(Presence);
            await UntilAsync(() => eye.Calls.Holding > 0, "An ask that hangs");

            typed = Stopwatch.GetTimestamp();
            await input.WriteLineAsync("exit");
        });

        var ended = Stopwatch.GetElapsedTime(typed);
        Assert.Multiple(() =>
        {
            Assert.That(ReadLog(), Does.Match(
                @"\[INFO\] The Eye noticed something at \d{4}-\d\d-\d\dT[\d:]{8}\.\d{3}Z, by the motion sensor\."));
            Assert.That(written.Split('\n').Where(line => line.Contains("noticed")),
                Has.One.Items.And.All.Match(@"^\* \d\d:\d\d:\d\d  The motion sensor noticed something\r?$"));
            Assert.That(model.Requests, Is.Zero);
            Assert.That(ended, Is.LessThan(TimeSpan.FromSeconds(3)));
        });
    }

    /// <summary>
    /// The real program with the switch on says at its start that it can't look yet, and wakes it for a movement while
    /// the person types nothing. A model that never answers doesn't hold up the chat's end.
    /// </summary>
    [Test]
    public async Task TheRealProgram_WakesTheAi_AndEndsWhileItHangs()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        await using var model = await StandInModel.StartAsync(keepsSilent: true);
        var start = _chat.PrepareForTheEye((EyeTools.MovingHashSetting, await HashOfAsync(hasNoMotors: false)),
            ("Llm:Profiles:anthropic:Endpoint", model.Address), ("Pictures:LookByThemselves", "true"));
        var typed = 0L;

        var written = await RunToItsEndAsync(start, exitCode: 0, async input =>
        {
            eye.Presence.Sense(new PresenceReading(new RadarReading(false, 0), new HeatReading(false)));
            var asks = eye.Calls.CountOf(Presence);
            await UntilAsync(() => eye.Calls.CountOf(Presence) >= asks + 2, "An ask of the sensors");
            eye.Presence.Sense(new PresenceReading(new RadarReading(true, 4), new HeatReading(true)));
            await UntilAsync(() => model.Requests > 0, "The woken AI");

            typed = Stopwatch.GetTimestamp();
            await input.WriteLineAsync("exit");
        });

        var ended = Stopwatch.GetElapsedTime(typed);
        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("I can't look until you turn on Pictures:GoToTheAi. Your Eye is on."));
            Assert.That(written, Does.Contain("The motion sensor and the radar noticed something"));
            Assert.That(ended, Is.LessThan(TimeSpan.FromSeconds(3)));
        });
    }

    /// <summary>
    /// The real program with one question, whose model takes its time, asks the Eye for no reading of its own.
    /// </summary>
    [Test]
    public async Task ASingleQuestion_HasNoListener()
    {
        await using var eye = await PretendEye.StartAsync();
        await using var model = await StandInModel.StartAsync(keepsSilent: true);
        var start = _chat.PrepareForTheEye((EyeTools.MovingHashSetting, await HashOfAsync(hasNoMotors: false)),
            ("Llm:Profiles:anthropic:Endpoint", model.Address));
        start.ArgumentList.Add("Do you notice anything?");
        // Nobody reads its screen here, and it is ended before it says anything.
        start.RedirectStandardOutput = start.RedirectStandardError = false;

        using var program = BenchProgram.Start(start);
        try
        {
            await model.Asked.WaitAsync(Patience);
            await Task.Delay(LongEnough);

            Assert.Multiple(() =>
            {
                Assert.That(program.HasExited, Is.False, "it still waits for its model");
                Assert.That(eye.Calls.Names, Is.Empty);
            });
        }
        finally
        {
            if (!program.HasExited) program.Kill(entireProcessTree: true);
            program.WaitForExit(Patience);
        }
    }

    /// <summary>
    /// A chat as the evals open one has no listener: in five seconds the Eye gets no call but the model's own.
    /// </summary>
    [Test]
    public async Task TheEvals_HaveNoListener()
    {
        await using var eye = await PretendEye.StartAsync();

        await BenchChat.RunAsync(async _ => await Task.Delay(LongEnough));

        Assert.That(eye.Calls.Names, Is.Empty);
    }

    /// <summary>All that is in the program's log by now, which it may still have open.</summary>
    private string ReadLog() => _chat.ReadLog();

    /// <summary>Waits until this holds, and fails naming it when it never does.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (over.IsCancellationRequested) Assert.Fail($"{what} never came in {Patience}.");
            await Task.Delay(TimeSpan.FromMilliseconds(20), CancellationToken.None);
        }
    }
}
