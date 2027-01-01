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
/// The Manager's two lanes in the real program: one for what the person types and one for what the watch wakes. With
/// Haiku as the Manager neither waits for the other. Gemma on this computer is asked one thing at a time, so there the
/// second waits for the first and then comes.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class LanesOfTheProgramTests
{
    /// <summary>The main setup, with Haiku as the Manager and Gemma that looks.</summary>
    private const string HaikuManages = "haiku-gemma.json";

    /// <summary>Gemma as both, so photos wait in the same line.</summary>
    private const string GemmaDoesBoth = "gemma-gemma.json";

    /// <summary>Gemma as the Manager and Haiku that looks.</summary>
    private const string GemmaManages = "gemma-haiku.json";

    /// <summary>What the log says once the program itself told who is in a photo.</summary>
    private const string ToldByTheProgram = "reached the screen: the people in the photo";

    /// <summary>Long enough for a request that doesn't wait to arrive, and far shorter than any time limit.</summary>
    private static readonly TimeSpan AWhile = TimeSpan.FromSeconds(3);

    /// <summary>
    /// With Haiku as the Manager, somebody who comes while a typed question's answer is on its way is looked at, and
    /// the Manager is woken for them beside that answer.
    /// </summary>
    [Test]
    public async Task HaikuManages_TheWakeDoesNotWaitForATypedAnswer()
    {
        await using var stage = await Stage.StartAsync(HaikuManages, IsTyped);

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
    /// With Gemma as the Manager the wake waits for the typed answer and comes after it. Haiku reads the photo
    /// meanwhile, and the program tells who is there without waiting for either.
    /// </summary>
    [Test]
    public async Task GemmaManages_TheWakeComesAfterATypedAnswer_AndThePhotoIsReadAndToldMeanwhile()
    {
        await using var stage = await Stage.StartAsync(GemmaManages, IsTyped);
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

        Assert.That(wokenMeanwhile, Is.False, "Gemma is asked one thing at a time");
        Assert.That(written, Does.Contain(ManOneIsThere));
    }

    /// <summary>
    /// With Gemma as both, the photo and the wake wait for the typed answer and come after it in that order, and the
    /// person is told of who came.
    /// </summary>
    [Test]
    public async Task GemmaDoesBoth_ThePhotoAndThenTheWakeComeAfterATypedAnswer()
    {
        await using var stage = await Stage.StartAsync(GemmaDoesBoth, IsTyped);
        var (before, meanwhile) = (0, 0);

        var written = await stage.RunAsync(async typing =>
        {
            await AskAsync(typing);
            await stage.UntilAskedAsync(IsTyped, "The question at the Manager");
            before = stage.Gemma.Bodies.Count;
            await stage.SomebodyComesAsync();
            await stage.UntilLoggedAsync("The Eye noticed something");
            await Task.Delay(AWhile);
            meanwhile = stage.Gemma.Bodies.Count;
            stage.Release();
            await stage.UntilAskedAsync(IsWoken, "The wake after the answer");
        });

        var after = stage.Gemma.Bodies.Skip(before).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(meanwhile, Is.EqualTo(before), "Gemma is asked one thing at a time");
            Assert.That(after.FindIndex(IsWoken), Is.GreaterThan(0), "the photo was read before the wake");
            Assert.That(written, Does.Contain(ManOneIsThere));
        });
    }

    /// <summary>
    /// With Haiku as the Manager a typed question is answered while the woken Manager hangs, and leaving ends both.
    /// </summary>
    [Test]
    public async Task HaikuManages_ATypedQuestionDoesNotWaitForAWokenTurn_AndLeavingEndsBoth()
    {
        await using var stage = await Stage.StartAsync(HaikuManages, IsWoken);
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

    /// <summary>With Gemma as the Manager a typed question waits for the woken turn, and is asked after it.</summary>
    [TestCase(GemmaDoesBoth)]
    [TestCase(GemmaManages)]
    public async Task GemmaManages_ATypedQuestionComesAfterAWokenTurn(string icon)
    {
        await using var stage = await Stage.StartAsync(icon, IsWoken);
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

        Assert.That(askedMeanwhile, Is.False, "Gemma is asked one thing at a time");
    }

    /// <summary>With Gemma as the Manager, leaving ends a woken turn that hangs, and doesn't wait for it.</summary>
    [TestCase(GemmaDoesBoth)]
    [TestCase(GemmaManages)]
    public async Task GemmaManages_LeavingEndsAWokenTurnThatHangs(string icon)
    {
        await using var stage = await Stage.StartAsync(icon, IsWoken);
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

    /// <summary>
    /// While the woken Manager hangs, a Looking agent with a model of its own goes on reading the photos that come.
    /// </summary>
    [TestCase(HaikuManages)]
    [TestCase(GemmaManages)]
    public async Task WhileTheWokenManagerHangs_TheNextPhotosAreRead(string icon)
    {
        await using var stage = await Stage.StartAsync(icon, IsWoken, hasFastPhotos: true);
        var (manager, looking) = icon == HaikuManages ? (stage.Haiku, stage.Gemma) : (stage.Gemma, stage.Haiku);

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
