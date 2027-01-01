using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Transport.Sockets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.FastPhotos.Reading;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.IntegrationTests.Hosting;
using Nagwag.Devices.Service.Kept;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Streaming.Reading;

namespace Nagwag.Devices.Service.IntegrationTests.Guards;

/// <summary>
/// Answers with a watch's photos on a real socket: one is on its way out at a time, and somebody who doesn't take
/// theirs keeps the others waiting only so long.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
[Category("Integration")]
[NonParallelizable]
public sealed class WatchAnswerTests
{
    private const string Address = "http://127.0.0.1:5123/mcp";
    private const int MiB = 1024 * 1024;

    /// <summary>How long one call may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>
    /// Somebody asks for 4 MiB of photos and doesn't take them. Whoever asks next is told to ask again. Once the first
    /// has gone, or its half minute is over and its connection is cut, the next has the photos.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task WhileOneAnswerIsStillSent_NoOtherIsWritten(bool leavesByItself)
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var service = CreateService(clock);
        await service.StartAsync();
        FillWithPhotos(service.Services.GetRequiredService<KeptPictures>());
        using var client = new HttpClient(new SocketsHttpHandler { ConnectCallback = ConnectAsync });

        // Its first byte comes only once the photos are written out, after the headers.
        using var slow = await AskAsync(client);
        await using var taken = await slow.Content.ReadAsStreamAsync();
        await taken.ReadExactlyAsync(new byte[1]).AsTask().WaitAsync(Patience);
        var meanwhile = await ReadAsync(client);
        if (leavesByItself) slow.Dispose();
        else clock.Advance(AnswerTurn.LongestSending);
        var after = await ReadAsync(client);

        Assert.Multiple(() =>
        {
            Assert.That(meanwhile, Does.Contain("sends one such answer at a time. Ask again in a"));
            Assert.That(meanwhile, Does.Not.Contain("image/jpeg"));
            Assert.That(after, Does.Contain("image/jpeg"));
        });
        if (!leavesByItself)
            Assert.That(async () => await taken.CopyToAsync(Stream.Null).WaitAsync(Patience),
                Throws.InstanceOf<IOException>(), "the slow one had its whole answer");
    }

    /// <summary>
    /// The watch's own line asks the Eye where its queue ends and has the last number with no photo, and reads on from
    /// any number before it.
    /// </summary>
    [Test]
    public async Task TheEndOfTheQueue_ComesWithoutAPhoto()
    {
        await using var service = CreateService(new FakeTimeProvider(DateTimeOffset.UtcNow));
        await service.StartAsync();
        var kept = service.Services.GetRequiredService<KeptPictures>();
        FillWithPhotos(kept);
        using var patience = new CancellationTokenSource(Patience);
        var log = new WatchLog(NullLogger.Instance);
        await using var line = await EyeWatchLine.OpenAsync(new Uri(Address), PhotoLimits.Default, log, patience.Token);

        var end = await line.FindEndAsync(kept.Start, patience.Token);
        var after = await line.ReadAsync(new KeptNumber(kept.Start, end.ReadUpTo!.Place - 1), patience.Token);

        Assert.That((end.Start, end.Parts.Count, end.ReadUpTo.Place), Is.EqualTo((kept.Start, 0, 4L)));
        Assert.That(after.Parts.Select(part => part.Number), Is.EqualTo(new[] { end.ReadUpTo }));
    }

    /// <summary>
    /// The service with fast photos on, over a pretend camera, on a port and a clock of the test's own. Its sockets
    /// keep nothing back, since Windows takes one write of any size at once and would hide a reader that takes nothing.
    /// </summary>
    private static DeviceHost CreateService(TimeProvider clock) =>
        RealCamera.Create(new PretendCamera(), "--Connection:Port=5123", "--CameraFeed:KeepOpen=True",
                "--CameraFeed:FastPhotos=True", "--Bench:PicturesInWatching=True")
            .WithWebHost(web => web.ConfigureServices(services => services.AddSingleton(clock)
                .Configure<SocketTransportOptions>(sockets => sockets.CreateBoundListenSocket = CreateListener)))
            .Build();

    /// <summary>The server's own listening socket, whose connections have no room for what goes out.</summary>
    private static Socket CreateListener(EndPoint at)
    {
        var listener = SocketTransportOptions.CreateDefaultBoundListenSocket(at);
        listener.SendBufferSize = 0;
        return listener;
    }

    /// <summary>Puts in as many photos as one answer may hold, each with its strip.</summary>
    private static void FillWithPhotos(KeptPictures kept)
    {
        for (var photo = 0; photo < KeptGroupResource.MostBytes / MiB; photo++)
        {
            var taken = new CameraFrame(new byte[MiB], DateTimeOffset.UtcNow, PictureReading.NotSaid);
            kept.Add(new KeptShot(taken, Measurement.Of(40), 1, true));
            Assert.That(kept.TryTakeForStrip(out var number, out var frame), Is.True);
            kept.FinishStrip(number, new FrameWithStrip(frame, StripRows: 60, PhotoRows: 1296));
        }
    }

    /// <summary>
    /// Connects with little room for what comes in, or the computer itself would take a whole answer nobody reads.
    /// </summary>
    private static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext to, CancellationToken token)
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
        {
            ReceiveBufferSize = 8192
        };
        await socket.ConnectAsync(to.DnsEndPoint, token);
        return new NetworkStream(socket, ownsSocket: true);
    }

    /// <summary>Asks for the photos and comes back once the answer begins, with none of it taken.</summary>
    private static async Task<HttpResponseMessage> AskAsync(HttpClient client)
    {
        // Every photo there is, of the device by its shipped name.
        const string call = """
            {"jsonrpc":"2.0","id":1,"method":"resources/read","params":{"uri":"nagwag://camera/camera/watch"}}
            """;
        using var request = new HttpRequestMessage(HttpMethod.Post, Address);
        request.Content = new StringContent(call, new MediaTypeHeaderValue("application/json"));
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead).WaitAsync(Patience);
    }

    /// <summary>Asks for the photos and takes the whole answer.</summary>
    private static async Task<string> ReadAsync(HttpClient client)
    {
        using var answer = await AskAsync(client);
        return await answer.Content.ReadAsStringAsync().WaitAsync(Patience);
    }
}
