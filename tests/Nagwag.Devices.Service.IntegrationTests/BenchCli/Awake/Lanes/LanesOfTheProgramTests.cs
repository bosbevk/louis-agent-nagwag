using System.Diagnostics;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Thinking.IconProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Lanes;

/// <summary>
/// The Manager's two lanes in the real program: one for what the person types and one for what the watch wakes. Neither
/// waits for the other, but where Gemma on this computer does both jobs: there they take turns, and no photo waits for
/// either.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class LanesOfTheProgramTests
{
    /// <summary>The main setup, with Haiku as the Manager and Gemma that looks.</summary>
    private const string HaikuManages = "haiku-gemma.json";

    /// <summary>Gemma as both, with one place for the photos and one for the Manager.</summary>
    private const string GemmaDoesBoth = "gemma-gemma.json";

    /// <summary>Gemma as the Manager and Haiku that looks.</summary>
    private const string GemmaManages = "gemma-haiku.json";

    /// <summary>What the log says once the program itself told who is in a photo.</summary>
    private const string ToldByTheProgram = "reached the screen: the people in the photo";

    /// <summary>Long enough for a request that doesn't wait to arrive, and far shorter than any time limit.</summary>
    private static readonly TimeSpan AWhile = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Somebody who comes while a typed question's answer is on its way is looked at, and the Manager is woken for them
    /// beside that answer.
    /// </summary>
    [TestCase(HaikuManages)]
    [TestCase(GemmaManages)]
    public async Task TheWakeDoesNotWaitForATypedAnswer(string icon)
    {
        await using var stage = await Stage.StartAsync(icon, IsTyped);

        var written = await stage.RunAsync(async typing =>
        {
            await AskAsync(typing);
            await stage.UntilAskedAsync(IsTyped, "The question at the Manager");
            await stage.SomebodyComesAsync();
            await stage.UntilAskedAsync(IsWoken, "A wake beside the answer");
            stage.Release();
        });

        Assert.That(written, Does.Contain(ManOneIsThere));
    }

    /// <summary>
    /// With Gemma as both, the photo is read and told of while the typed answer is on its way. The wake waits for that
    /// answer and comes after it.
    /// </summary>
    [Test]
    public async Task GemmaDoesBoth_ThePhotoIsReadAndToldDuringATypedAnswer_AndTheWakeComesAfterIt()
    {
        await using var stage = await Stage.StartAsync(GemmaDoesBoth, IsTyped);
        var wokenMeanwhile = true;

        var written = await stage.RunAsync(async typing =>
        {
            await AskAsync(typing);
            await stage.UntilAskedAsync(IsTyped, "The question at the Manager");
            await stage.SomebodyComesAsync();
            await stage.UntilLoggedAsync(ToldByTheProgram);
            await Task.Delay(AWhile);
            wokenMeanwhile = stage.WasAsked(IsWoken);
            stage.Release();
            await stage.UntilAskedAsync(IsWoken, "The wake after the answer");
        });

        Assert.That(wokenMeanwhile, Is.False, "the Manager has one place");
        Assert.That(written, Does.Contain(ManOneIsThere));
    }

    /// <summary>A typed question is answered while the woken Manager hangs, and leaving ends both.</summary>
    [TestCase(HaikuManages)]
    [TestCase(GemmaManages)]
    public async Task ATypedQuestionDoesNotWaitForAWokenTurn_AndLeavingEndsBoth(string icon)
    {
        await using var stage = await Stage.StartAsync(icon, IsWoken);
        var left = 0L;

        await stage.RunAsync(async typing =>
        {
            await stage.SomebodyComesAsync();
            await stage.UntilAskedAsync(IsWoken, "A wake");
            await AskAsync(typing);
            await stage.UntilAskedAsync(IsTyped, "The question at the Manager");
            left = Stopwatch.GetTimestamp();
            await typing.WriteLineAsync("exit");
        });

        Assert.That(Stopwatch.GetElapsedTime(left), Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    /// <summary>With Gemma as both a typed question waits for the woken turn, and is asked after it.</summary>
    [Test]
    public async Task GemmaDoesBoth_ATypedQuestionComesAfterAWokenTurn()
    {
        await using var stage = await Stage.StartAsync(GemmaDoesBoth, IsWoken);
        var askedMeanwhile = true;

        await stage.RunAsync(async typing =>
        {
            await stage.SomebodyComesAsync();
            await stage.UntilAskedAsync(IsWoken, "A wake");
            await AskAsync(typing);
            await Task.Delay(AWhile);
            askedMeanwhile = stage.WasAsked(IsTyped);
            stage.Release();
            await stage.UntilAskedAsync(IsTyped, "The question after the woken turn");
        });

        Assert.That(askedMeanwhile, Is.False, "the Manager has one place");
    }

    /// <summary>With Gemma as both, leaving ends a woken turn that hangs, and doesn't wait for it.</summary>
    [Test]
    public async Task GemmaDoesBoth_LeavingEndsAWokenTurnThatHangs()
    {
        await using var stage = await Stage.StartAsync(GemmaDoesBoth, IsWoken);
        var left = 0L;

        await stage.RunAsync(async typing =>
        {
            await stage.SomebodyComesAsync();
            await stage.UntilAskedAsync(IsWoken, "A wake");
            left = Stopwatch.GetTimestamp();
            await typing.WriteLineAsync("exit");
        });

        Assert.That(Stopwatch.GetElapsedTime(left), Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    /// <summary>While the woken Manager hangs, the Looking agent goes on reading the photos that come.</summary>
    [TestCase(HaikuManages)]
    [TestCase(GemmaManages)]
    [TestCase(GemmaDoesBoth)]
    public async Task WhileTheWokenManagerHangs_TheNextPhotosAreRead(string icon)
    {
        await using var stage = await Stage.StartAsync(icon, IsWoken, hasFastPhotos: true);
        var manager = icon == HaikuManages ? stage.Haiku : stage.Gemma;
        var looking = icon == GemmaManages ? stage.Haiku : stage.Gemma;

        await stage.RunAsync(async typing =>
        {
            await stage.SomebodyComesAsync();
            await stage.UntilAskedAsync(IsWoken, "A wake");
            var before = looking.Bodies.Count;
            await UntilAsync(() => looking.Bodies.Count >= before + 4, "Two more photos at the Looking agent",
                stage.Program.ReadLog);
            await typing.WriteLineAsync("exit");
        });

        Assert.That(manager.Bodies.Count(IsWoken), Is.EqualTo(1), "the Manager never answered its one turn");
    }

    /// <summary>Types the question.</summary>
    private static async Task AskAsync(TextWriter typing)
    {
        await typing.WriteLineAsync(Question);
        await typing.FlushAsync();
    }

    /// <summary>The program with an icon's settings, an Eye, and both models' servers, which hold one kind.</summary>
    private sealed class Stage : IAsyncDisposable
    {
        private readonly TaskCompletionSource _sign = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly string _icon;
        private readonly PretendEye _eye;

        private Stage(string icon, PretendEye eye, Func<string, bool> isHeld)
        {
            (_icon, _eye) = (icon, eye);
            Haiku = Stand();
            Gemma = Stand();

            ModelStandIn Stand() => new()
            {
                Words = OneMan(),
                Running = "gemma-4-e4b",
                BeforeAnswer = body => isHeld(body) ? _sign.Task : Task.CompletedTask
            };
        }

        /// <summary>The program.</summary>
        public ChatProgram Program { get; } = new();

        /// <summary>Haiku's server.</summary>
        public ModelStandIn Haiku { get; }

        /// <summary>Gemma's server.</summary>
        public ModelStandIn Gemma { get; }

        /// <summary>One whose models answer no request of this kind until it is released.</summary>
        public static async Task<Stage> StartAsync(string icon, Func<string, bool> isHeld,
            bool hasFastPhotos = false) =>
            new(icon, await StartInAnAlertAsync(hasFastPhotos: hasFastPhotos), isHeld);

        /// <summary>Lets the answers go that were held back, those to come too.</summary>
        public void Release() => _sign.TrySetResult();

        /// <summary>Runs the program to its end, with this done once it asks for a line.</summary>
        public async Task<string> RunAsync(Func<TextWriter, Task> onceItAsks) =>
            await RunToItsEndAsync(await PrepareAsync(Program, _icon, Haiku, Gemma), exitCode: 0, onceItAsks);

        /// <summary>Has both sensors notice somebody.</summary>
        public async Task SomebodyComesAsync()
        {
            await PassAsksAsync(_eye, 2);
            _eye.Presence.Sense(Reading(someone: true));
        }

        /// <summary>Whether either model was sent such a request.</summary>
        public bool WasAsked(Func<string, bool> isSuch) => Haiku.Bodies.Concat(Gemma.Bodies).Any(isSuch);

        /// <summary>Waits until one was.</summary>
        public Task UntilAskedAsync(Func<string, bool> isSuch, string what) =>
            UntilAsync(() => WasAsked(isSuch), what, Program.ReadLog);

        /// <summary>Waits until the program's log says this.</summary>
        public Task UntilLoggedAsync(string words) =>
            UntilAsync(() => Program.ReadLog().Contains(words, StringComparison.Ordinal), words, Program.ReadLog);

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            Haiku.Dispose();
            Gemma.Dispose();
            Program.Dispose();
            await _eye.DisposeAsync();
        }
    }
}
