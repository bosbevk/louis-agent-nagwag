using System.Diagnostics;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Thinking.IconProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Lanes;

/// <summary>
/// The Manager's two lanes in the real program, with Haiku and with Gemma as the Manager: one for what the person types
/// and one for what the watch wakes, neither of which waits for the other's model.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class LanesOfTheProgramTests
{
    /// <summary>Somebody who comes while a typed question's answer is on its way is looked at and told of.</summary>
    [TestCase("haiku-gemma.json")]
    [TestCase("gemma-gemma.json")]
    [TestCase("gemma-haiku.json")]
    public async Task WhileATypedAnswerRuns_TheWatchWakesTheManager(string icon)
    {
        await using var eye = await StartInAnAlertAsync();
        using var program = new ChatProgram();
        var woke = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var haiku = Stand(body => IsTyped(body) ? woke.Task : Task.CompletedTask);
        using var gemma = Stand(body => IsTyped(body) ? woke.Task : Task.CompletedTask);

        var written = await RunToItsEndAsync(await PrepareAsync(program, icon, haiku, gemma), exitCode: 0,
            async typing =>
            {
                await typing.WriteLineAsync(Question);
                await typing.FlushAsync();
                await UntilAsync(() => Has(haiku, gemma, IsTyped), "The question at the Manager", program.ReadLog);
                await PassAsksAsync(eye, 2);
                eye.Presence.Sense(Reading(someone: true));
                await UntilAsync(() => Has(haiku, gemma, IsWoken), "A wake beside the answer", program.ReadLog);
                woke.SetResult();
            });

        Assert.That(written, Does.Contain(ManOneIsThere));
    }

    /// <summary>
    /// A typed question is answered while the woken Manager hangs, and leaving ends that one with the program.
    /// </summary>
    [TestCase("haiku-gemma.json")]
    [TestCase("gemma-gemma.json")]
    public async Task WhileTheWokenManagerHangs_AQuestionIsAnswered_AndLeavingEndsBoth(string icon)
    {
        await using var eye = await StartInAnAlertAsync();
        using var program = new ChatProgram();
        using var haiku = Stand(body => IsWoken(body) ? new TaskCompletionSource().Task : Task.CompletedTask);
        using var gemma = Stand(body => IsWoken(body) ? new TaskCompletionSource().Task : Task.CompletedTask);
        var left = 0L;

        await RunToItsEndAsync(await PrepareAsync(program, icon, haiku, gemma), exitCode: 0, async typing =>
        {
            await PassAsksAsync(eye, 2);
            eye.Presence.Sense(Reading(someone: true));
            await UntilAsync(() => Has(haiku, gemma, IsWoken), "A wake", program.ReadLog);
            await typing.WriteLineAsync(Question);
            await typing.FlushAsync();
            await UntilAsync(() => Has(haiku, gemma, IsTyped), "The question at the Manager", program.ReadLog);
            left = Stopwatch.GetTimestamp();
            await typing.WriteLineAsync("exit");
        });

        Assert.That(Stopwatch.GetElapsedTime(left), Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    /// <summary>
    /// While the woken Manager hangs, the main setup goes on taking photos and has each read by the Looking agent.
    /// </summary>
    [Test]
    public async Task WhileTheWokenManagerHangs_TheNextPhotosAreRead()
    {
        await using var eye = await StartInAnAlertAsync(hasFastPhotos: true);
        using var program = new ChatProgram();
        using var haiku = Stand(body => IsWoken(body) ? new TaskCompletionSource().Task : Task.CompletedTask);
        using var gemma = Stand(_ => Task.CompletedTask);

        await RunToItsEndAsync(await PrepareAsync(program, "haiku-gemma.json", haiku, gemma), exitCode: 0,
            async typing =>
            {
                await PassAsksAsync(eye, 2);
                eye.Presence.Sense(Reading(someone: true));
                await UntilAsync(() => Has(haiku, gemma, IsWoken), "A wake", program.ReadLog);
                var before = gemma.Bodies.Count();
                await UntilAsync(() => gemma.Bodies.Count() >= before + 4, "Two more photos at the Looking agent",
                    program.ReadLog);
                await typing.WriteLineAsync("exit");
            });

        Assert.That(haiku.Bodies.Count(IsWoken), Is.EqualTo(1), "the Manager never answered its one turn");
    }

    /// <summary>A model's server that says of each photo that it shows one man.</summary>
    private static ModelStandIn Stand(Func<string, Task> before) => new()
    {
        Words = OneMan(),
        Running = "gemma-4-e4b",
        BeforeAnswer = before
    };

    /// <summary>Whether either server was sent such a request.</summary>
    private static bool Has(ModelStandIn haiku, ModelStandIn gemma, Func<string, bool> isSuch) =>
        haiku.Bodies.Concat(gemma.Bodies).Any(isSuch);
}
