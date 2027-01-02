using Nagwag.Bench.Testing.Awake;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Fast.FastStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Fast;

/// <summary>
/// The line at the bottom beside a whole chat, while photos come from a whole pretend Eye and some are lost.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class BarBesideChatTests
{
    /// <summary>The bar and the chat tell of the same lost photos, and the bar of as many as came.</summary>
    [Test]
    public async Task TheBarAndTheChat_TellTheSameNumbers()
    {
        var disk = new LosingKeeper();
        await WatchAsync(hasFastPhotos: true, _ => Task.CompletedTask, async (eye, woken, chat) =>
        {
            await using var bar = new ShownBar(chat);
            await UntilAsync(() => disk.Came >= 9, "The ninth photo");
            eye.Presence.Sense(Reading(someone: false));

            await UntilAsync(() => woken.Lines.Any(IsTheLoss), "The loss in the chat",
                () => string.Join(" | ", woken.Lines));
            await UntilAsync(() => bar.Line.Contains(LostOf(disk.Came)), "The loss in the bar", () => bar.Line);

            Assert.Multiple(() =>
            {
                Assert.That(bar.Line, Does.StartWith("Spent: ").And.Not.StartWith("Spent: not counted"));
                Assert.That(woken.Lines.Count(line => line.Contains(" lost")), Is.EqualTo(1));
            });
        }, disk);
    }

    /// <summary>In quiet no photo is counted and no loss told, and afterwards the chat tells of what is in the bar.
    /// </summary>
    [Test]
    public async Task Quiet_StopsBoth()
    {
        var disk = new LosingKeeper();
        await WatchAsync(hasFastPhotos: true, _ => Task.CompletedTask, async (eye, woken, chat) =>
        {
            await using var bar = new ShownBar(chat);
            await UntilAsync(() => disk.Came >= 7, "The seventh photo");
            woken.Type("quiet");
            // A photo already on its way still comes, and counts.
            await Task.Delay(TimeSpan.FromSeconds(1));
            var came = disk.Came;
            await UntilAsync(() => bar.Line.Contains(LostOf(came)), "The count at quiet", () => bar.Line);
            await Task.Delay(TimeSpan.FromSeconds(4));

            Assert.Multiple(() =>
            {
                Assert.That(disk.Came, Is.EqualTo(came));
                Assert.That(bar.Line, Does.Contain(LostOf(came)));
                Assert.That(woken.Lines, Has.None.Contain(" lost"));
            });

            eye.Presence.Sense(Reading(someone: false));
            await PassAsksAsync(eye, 2);
            woken.Type("listen");
            await UntilAsync(() => woken.Lines.Any(IsTheLoss), "The loss after quiet",
                () => string.Join(" | ", woken.Lines));
            Assert.That(bar.Line, Does.Contain($"Photos lost: {LosingKeeper.Lost} of "));
        }, disk);
    }

    /// <summary>
    /// While a write hangs and a model thinks, the bar goes on each second and counts the photos that come.
    /// </summary>
    [Test]
    public async Task TheBar_WaitsForNeitherTheDiskNorAModel()
    {
        var disk = new LosingKeeper(hangsAt: 3);
        var isThinking = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thought = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await WatchAsync(hasFastPhotos: true, stop =>
        {
            isThinking.TrySetResult();
            return thought.Task.WaitAsync(stop);
        }, async (eye, _, chat) =>
        {
            await using var bar = new ShownBar(chat);
            await UntilAsync(() => disk.Came >= 12 && isThinking.Task.IsCompleted, "Photos beside both that hang");
            await UntilAsync(() => bar.Line.Contains(LostOf(disk.Came)), "The count beside both", () => bar.Line);
            var longest = bar.LongestBetweenLooks;
            disk.LetGo();
            thought.SetResult();
            eye.Presence.Sense(Reading(someone: false));

            // A disk that hangs holds the photos up for five seconds.
            Assert.That(longest, Is.LessThan(TimeSpan.FromSeconds(4)));
        }, disk);
    }

    /// <summary>Whether this is the chat's line on the lost photos, which has the time before its words.</summary>
    private static bool IsTheLoss(string line) =>
        line.EndsWith("  3 photos were lost: the disk was full.", StringComparison.Ordinal);

    /// <summary>
    /// The bar's words on the photos, of which this many came. How many weren't looked at may stand behind them.
    /// </summary>
    private static string LostOf(int came)
    {
        var arrived = (came - LosingKeeper.Lost) * 100 / came;
        return $" · Photos lost: {LosingKeeper.Lost} of {came}, {arrived}% success (disk full)";
    }
}
