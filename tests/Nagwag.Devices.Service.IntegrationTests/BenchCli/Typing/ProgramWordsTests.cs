using System.Diagnostics;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typing;

/// <summary>
/// The program's own lines and words in the framework's own chat. Its screen here is a plain one, which keeps a line
/// until the chat next writes, so that a line comes with no key pressed is the framework's to show, in its colour chat.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ProgramWordsTests
{
    private const string Quiet = "Quiet now: until you type listen, no lines and no photos by themselves. " +
                                 "I'll still tell you if I can't hear the Eye.";

    private const string Away = "I can't hear the Eye right now, so what you typed didn't run, and a waiting " +
                                "question counts as no. Try it again in a moment.";

    private const string Over = "This chat is over. What you just typed was not run.";

    private static readonly HealthRead Unread = HealthRead.Unread(new TimeoutException());

    /// <summary>
    /// Movement at an open question is held back, becomes one line with one number, and no AI is asked because of it.
    /// </summary>
    [Test]
    public async Task AfterALongQuestion_OneLineComes()
    {
        await using var eye = await PretendEye.StartAsync();
        var model = AskingToTurn();

        var shown = await BenchChat.TypeBesideAsync(model, Unread, () => Unread, (line, tell) =>
        {
            if (line != "n") return;
            // One moment for all, or a second that turns in between would have the line name two times.
            var now = DateTimeOffset.UtcNow;
            for (var i = 0; i < 15; i++) tell(new News(EyeNews.RadarNoticed, now));
            // The lines are said by a thread of their own, which has far longer here than it needs.
            Thread.Sleep(TimeSpan.FromSeconds(1));
        }, "Go on.", "n");

        Assert.Multiple(() =>
        {
            Assert.That(shown.Split("The radar noticed something"), Has.Length.EqualTo(2), shown);
            Assert.That(shown, Does.Contain("The radar noticed something 15 times since "));
            Assert.That(eye.Camera.Orders, Is.Empty);
            Assert.That(model.Requests.All, Has.Count.EqualTo(2), "The question and what came of the no.");
        });
    }

    /// <summary>
    /// The word at a question is no yes: the turn doesn't run, the answer comes, and the AI never reads the word.
    /// </summary>
    [TestCase("quiet")]
    [TestCase("QUIET ")]
    public async Task Quiet_AtAQuestion_IsNoYes(string typed)
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        var model = AskingToTurn();

        var shown = await BenchChat.TypeBesideAsync(model, Unread, () => Unread, (_, _) => { }, "Go on.", typed);

        Assert.Multiple(() =>
        {
            Assert.That(eye.Camera.Orders, Is.Empty);
            Assert.That(shown, Does.Contain(Quiet));
        });
    }

    /// <summary>
    /// While the Eye is away a question asks no AI and a yes runs nothing, and the chat stays. Once it is back the same
    /// question goes through.
    /// </summary>
    [Test]
    public async Task WhileTheEyeIsAway_TheChatStays_AndRunsNothing()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        var opening = await EyeHealthReader.ReadAsync(eye.Address, EyeHealthLimits.Default);
        var model = AskingToTurn();
        // Away for the first question, there for the second, and away again for the yes.
        var health = new Queue<HealthRead>([Unread, opening, Unread]);

        var shown = await BenchChat.TypeBesideAsync(model, opening, health.Dequeue, (line, _) =>
        {
            if (line == "Again.") Assert.That(model.Requests.All, Is.Empty, "Nothing was asked while it was away.");
        }, "Go on.", "Again.", "y");

        Assert.Multiple(() =>
        {
            Assert.That(shown.Split(Away), Has.Length.EqualTo(3), shown);
            Assert.That(eye.Camera.Orders, Is.Empty);
            Assert.That(health, Is.Empty);
        });
    }

    /// <summary>
    /// The real program: both words are answered, also with the Eye gone, what else is typed then doesn't run, and it
    /// ends in time at the word for it.
    /// </summary>
    [Test]
    public async Task TheRealProgram_AnswersItsWords_AndStaysWhileTheEyeIsAway()
    {
        using var program = new ChatProgram();
        await using var eye = await PretendEye.StartAsync();
        var start = await PrepareAsync(program);
        var typed = 0L;

        var written = await ChatProgram.RunToItsEndAsync(start, exitCode: 0, async input =>
        {
            await eye.DisposeAsync();
            foreach (var line in new[] { "quiet", "take a photo", "listen", "exit" })
            {
                typed = Stopwatch.GetTimestamp();
                await input.WriteLineAsync(line);
                await input.FlushAsync();
                // So the last one is typed at a prompt, and its time is the end's alone.
                if (line != "exit") await Task.Delay(TimeSpan.FromSeconds(7));
            }
        });

        Assert.Multiple(() =>
        {
            Assert.That(Stopwatch.GetElapsedTime(typed), Is.LessThan(TimeSpan.FromSeconds(3)));
            Assert.That(written, Does.Contain(Quiet).And.Contain(Away).And.Contain("Listening again."));
            Assert.That(written, Does.Not.Contain(Over));
        });
    }

    /// <summary>
    /// The real program, where another Eye takes the first one's place: the line typed then says so, runs nothing and
    /// ends the chat, and the old words about an Eye that was closed don't come beside it.
    /// </summary>
    [Test]
    public async Task TheRealProgram_AtAnotherEye_SaysSoAndEnds()
    {
        using var program = new ChatProgram();
        await using var first = await PretendEye.StartAsync();
        var start = await PrepareAsync(program);

        var written = await ChatProgram.RunToItsEndAsync(start, exitCode: 1, async input =>
        {
            await first.DisposeAsync();
            await using var second = await PretendEye.StartAsync(hasNoMotors: true);
            await input.WriteLineAsync("take a photo");
            await input.FlushAsync();
            await Task.Delay(TimeSpan.FromSeconds(2));
        });

        Assert.Multiple(() =>
        {
            Assert.That(written.Split("Another Eye answers now, so I've stopped listening."), Has.Length.EqualTo(2),
                written);
            Assert.That(written.Split(Over), Has.Length.EqualTo(2));
            Assert.That(written, Does.Not.Contain("no longer answers as it did"));
        });
    }

    /// <summary>A model that asks for one turn, which waits for a yes.</summary>
    private static ScriptedModel AskingToTurn()
    {
        var model = new ScriptedModel();
        model.AddReply(EyeCall.Pan(10).Written());
        return model;
    }

    /// <summary>The program for the Eye that runs, with its tools accepted.</summary>
    private static async Task<ProcessStartInfo> PrepareAsync(ChatProgram program) =>
        program.PrepareForTheEye((EyeTools.MovingHashSetting, await ChatProgram.HashOfAsync(hasNoMotors: false)));
}
