using LouisAgent.Choices;
using Nagwag.Devices.Contract.Tools;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Fast.FastStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Fast;

/// <summary>
/// A photo every half second, from a whole pretend Eye through a whole chat to the model that reads them.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class FastPhotosTests
{
    private static readonly string Watch = DeviceTool.CameraWatch.Wire();

    /// <summary>
    /// The photos go on at their pace while a model thinks longer than a packet lasts, and the packets that waited are
    /// all read afterwards.
    /// </summary>
    /// <param name="thinks">How many seconds the model needs for the first packet.</param>
    /// <param name="moves">How many seconds somebody moves.</param>
    [TestCase(7, 8)]
    public async Task ThePhotosGoOn_WhileTheModelThinks(int thinks, int moves)
    {
        var packets = 0;
        var log = await WatchAsync(hasFastPhotos: true, async stop =>
        {
            if (Interlocked.Increment(ref packets) == 1) await Task.Delay(TimeSpan.FromSeconds(thinks), stop);
        }, async (eye, _, _) =>
        {
            await UntilAsync(() => Volatile.Read(ref packets) > 0, "The first packet at the model");
            await Task.Delay(TimeSpan.FromSeconds(moves - 4));
            eye.Presence.Sense(Reading(someone: false));
        });

        var line = log.Single(line => line.Contains(BurstLine) && line.Contains(" ended"));
        Assert.Multiple(() =>
        {
            Assert.That(CountIn(line, "Stills taken: "), Is.GreaterThan((moves - 4) * 3 / 2));
            Assert.That(CountIn(line, "packets read: "), Is.EqualTo(packets).And.GreaterThan(2));
            Assert.That(line, Does.Contain("failed: 0, dropped: 0"));
        });
    }

    /// <summary>Once the person asks for quiet, the Eye isn't asked for its camera any more.</summary>
    [Test]
    public async Task Quiet_EndsTheAsking()
    {
        var first = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var log = await WatchAsync(hasFastPhotos: true, stop =>
        {
            first.TrySetResult();
            return Task.Delay(Timeout.InfiniteTimeSpan, stop);
        }, async (eye, woken, _) =>
        {
            await UntilAsync(() => first.Task.IsCompleted, "The first packet at the model");
            woken.Type("quiet");
            // An ask that was on its way when quiet came may still land.
            await PassAsksAsync(eye, 2);
            var asks = eye.Calls.CountOf(Watch);
            await Task.Delay(TimeSpan.FromSeconds(4));

            Assert.That(eye.Calls.CountOf(Watch), Is.EqualTo(asks));
        });

        Assert.That(log.Single(line => line.Contains(BurstLine)), Does.Contain("ended: quiet was asked for"));
    }

    /// <summary>With fast photos off on the Eye, a movement is still looked at, and the person hears why.</summary>
    [Test]
    public async Task AnEyeWithoutThem_GoesOnWithSinglePhotos() => await WatchAsync(hasFastPhotos: false,
        _ => Task.CompletedTask, async (eye, woken, _) =>
        {
            const string why = "This Eye doesn't take a photo every half second, or that is switched off on it. I go " +
                               "on with single photos.";
            // It stands behind the time it was told at, as a lost photo does.
            await UntilAsync(() => woken.Lines.Any(line => line.EndsWith($"  {why}", StringComparison.Ordinal)),
                "The word about single photos", () => string.Join(" | ", woken.Lines));

            Assert.That((eye.Calls.CountOf(Watch), eye.Calls.CountOf(DeviceTool.CameraCaptureFrame.Wire())),
                Is.EqualTo((0, 1)));
        });

    /// <summary>The number that stands behind these words.</summary>
    private static int CountIn(string line, string words)
    {
        var from = line.IndexOf(words, StringComparison.Ordinal) + words.Length;
        return int.Parse(new string([.. line[from..].TakeWhile(char.IsAsciiDigit)]));
    }
}
