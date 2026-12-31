using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Awake;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Eye.Ports;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Reading.Doing;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Fast;

/// <summary>
/// A photo every half second, from a whole pretend Eye through a whole chat to the model that reads them. Its Eye has a
/// port of its own, so it can run beside a real one's.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class FastPhotosTests
{
    private const string Setting = "Awake:FastPhotos";
    private const string BurstLine = "The burst of stills after the photo of ";
    private const string Sits = """{"steps":[],"now":"sits","seen":"clear"}""";

    private static readonly string Watch = DeviceTool.CameraWatch.Wire();

    /// <summary>
    /// The photos go on at their pace while a model thinks longer than a packet lasts, and each packet it reads after
    /// the first is of all the time that passed.
    /// </summary>
    /// <param name="thinks">How many seconds the model needs for a packet.</param>
    /// <param name="moves">How many seconds somebody moves.</param>
    [TestCase(7, 8)]
    public async Task ThePhotosGoOn_WhileTheModelThinks(int thinks, int moves)
    {
        var packets = 0;
        var log = await WatchAsync(hasFastPhotos: true, async stop =>
        {
            Interlocked.Increment(ref packets);
            await Task.Delay(TimeSpan.FromSeconds(thinks), stop);
        }, async (eye, _) =>
        {
            await UntilAsync(() => Volatile.Read(ref packets) > 0, "The first packet at the model");
            await Task.Delay(TimeSpan.FromSeconds(moves - 4));
            eye.Presence.Sense(Reading(someone: false));
        });

        var line = log.Single(line => line.Contains(BurstLine) && line.Contains(" ended"));
        Assert.Multiple(() =>
        {
            Assert.That(CountIn(line, "Stills taken: "), Is.GreaterThan((moves - 4) * 3 / 2));
            Assert.That(CountIn(line, "packets read: "), Is.EqualTo(packets).And.GreaterThan(1));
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
        }, async (eye, woken) =>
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
        _ => Task.CompletedTask, async (eye, woken) =>
        {
            const string why = "This Eye doesn't take a photo every half second, or that is switched off on it. I go " +
                               "on with single photos.";
            await UntilAsync(() => woken.Lines.Contains(why), "The word about single photos",
                () => string.Join(" | ", woken.Lines));

            Assert.That((eye.Calls.CountOf(Watch), eye.Calls.CountOf(DeviceTool.CameraCaptureFrame.Wire())),
                Is.EqualTo((0, 1)));
        });

    /// <summary>
    /// Has somebody move before an Eye with this chat beside it, and gives back the log's lines once the watch for it
    /// is over.
    /// </summary>
    /// <param name="hasFastPhotos">Whether the Eye allows them.</param>
    /// <param name="think">What the model does before it answers about a packet.</param>
    /// <param name="during">What happens while they move.</param>
    private static async Task<string[]> WatchAsync(bool hasFastPhotos, Func<CancellationToken, Task> think,
        Func<PretendEye, WokenChat, Task> during)
    {
        await using var eye = await PretendEye.StartAsync(picturesInWatching: true, port: FreePort.Find(),
            fastPhotos: hasFastPhotos);
        using var photos = new PretendPhotos();
        var written = Directory.CreateTempSubdirectory("fast-photos-");
        var logs = Path.Combine(written.FullName, "logs");
        var settings = Switches();
        settings[Setting] = "true";
        settings["McpServers:Servers:eye:Address"] = eye.Address.ToString();
        settings["Agent:LogDirectory"] = logs;
        var model = new ScriptedModel
        {
            Usage = Small,
            Standing = (_, options, stop) => AnswerAsync(options, stop)
        };
        try
        {
            await BenchChat.RunAsync(model, settings, photos, async chat =>
            {
                await using var woken = await WokenChat.StartAsync(chat, eye);
                eye.Presence.Sense(Reading(someone: false));
                await PassAsksAsync(eye, 2);
                eye.Presence.Sense(Reading(someone: true));
                await during(eye, woken);
                if (hasFastPhotos)
                    await UntilAsync(() => ReadLog(logs).Any(line => line.Contains(BurstLine)), "The end in the log");
            });
            return ReadLog(logs);
        }
        finally
        {
            written.Delete(recursive: true);
        }

        // The AI has nothing new to tell, a photo shows one man, and a packet takes its time.
        async Task<AIContent> AnswerAsync(ChatOptions? options, CancellationToken stop)
        {
            if (options?.Tools is { Count: > 0 }) return End("NothingNew", "");
            if (options?.ResponseFormat is not ChatResponseFormatJson { SchemaName: nameof(DoingReading) })
                return new TextContent(OneMan());

            await think(stop);
            return new TextContent(Sits);
        }
    }

    /// <summary>All the lines of the log so far.</summary>
    private static string[] ReadLog(string folder) => !Directory.Exists(folder)
        ? []
        : [.. Directory.EnumerateFiles(folder, "*.log", SearchOption.AllDirectories).SelectMany(ReadLines)];

    private static string[] ReadLines(string path)
    {
        // The program still has it open.
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var text = new StreamReader(file);
        return text.ReadToEnd().Split('\n');
    }

    /// <summary>The number that stands behind these words.</summary>
    private static int CountIn(string line, string words)
    {
        var from = line.IndexOf(words, StringComparison.Ordinal) + words.Length;
        return int.Parse(new string([.. line[from..].TakeWhile(char.IsAsciiDigit)]));
    }
}
