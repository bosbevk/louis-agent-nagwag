using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Awake;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Eye.Ports;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Reading.Doing;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Fast;

/// <summary>
/// Somebody who moves before a whole pretend Eye that gives a photo every half second, with a whole chat beside it.
/// The Eye has a port of its own, so it can run beside a real one's.
/// </summary>
internal static class FastStage
{
    /// <summary>How the log's line on a finished watch starts.</summary>
    public const string BurstLine = "The burst of stills after the photo of ";

    private const string Setting = "Awake:FastPhotos";
    private const string Sits = """{"steps":[],"now":"sits","seen":"clear"}""";

    /// <summary>
    /// Has somebody move before an Eye with this chat beside it, and gives back the log's lines once the watch for it
    /// is over.
    /// </summary>
    /// <param name="hasFastPhotos">Whether the Eye allows them.</param>
    /// <param name="think">What the model does before it answers about a packet.</param>
    /// <param name="during">What happens while they move.</param>
    /// <param name="keeper">What keeps the watch's photos; none keeps none.</param>
    public static async Task<string[]> WatchAsync(bool hasFastPhotos, Func<CancellationToken, Task> think,
        Func<PretendEye, WokenChat, BenchChat, Task> during, IPhotoKeeper? keeper = null)
    {
        await using var eye = await PretendEye.StartAsync(picturesInWatching: true, port: FreePort.Find(),
            fastPhotos: hasFastPhotos);
        using var photos = new PretendPhotos { Keeper = keeper };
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
                await during(eye, woken, chat);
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

    /// <summary>The lines of one log file, which the program still has open.</summary>
    private static string[] ReadLines(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var text = new StreamReader(file);
        return text.ReadToEnd().Split('\n');
    }
}
