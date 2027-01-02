using System.Globalization;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Photos.Asking;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Testing;
using PictureReading = Nagwag.Devices.Contract.Camera.Pictures.Reported.PictureReading;

namespace Nagwag.Bench.Cli.Tests.Telling.Played;

/// <summary>
/// The camera, the person finder and the model of a played evening. Each photo and each answer comes at its own time,
/// and no real one is ever reached.
/// </summary>
internal sealed class PlayedEye(IReadOnlyList<PlayedPhoto> photos, DateTimeOffset day, TimeProvider clock)
    : IPhotoLine, IChatClient
{
    private const string Address = "nagwag://camera/played/frames/one";
    private const string APicture = "src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg";

    private readonly byte[] _still = File.ReadAllBytes(RepositoryFolder.PathOf(APicture));
    private volatile PlayedPhoto? _now;
    private int _asked;
    private int _steps;

    /// <summary>What finds people first.</summary>
    public PretendSpotter Finder { get; } = new(clock);

    /// <summary>How long this computer works on each photo and answer once it came, in real time.</summary>
    public TimeSpan WorksFor { get; set; }

    /// <summary>How many things were asked or answered so far.</summary>
    public int Steps => Volatile.Read(ref _steps);

    /// <summary>A time of this evening.</summary>
    public DateTimeOffset At(string time) => day + TimeSpan.Parse(time, CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public async Task<CallToolResult> AskAsync(CancellationToken ending)
    {
        Interlocked.Increment(ref _steps);
        var number = Interlocked.Increment(ref _asked) - 1;
        if (number >= photos.Count || photos[number].IsLost) await Task.Delay(Timeout.InfiniteTimeSpan, ending);

        var photo = photos[number];
        await WaitUntilAsync(photo.Taken, ending);
        (_now, Finder.Boxes, Finder.Vehicles) = (photo, photo.Boxes, photo.Vehicles);
        var reply = new FrameReply(At(photo.Taken), null, IsAdjusted: false, PictureReading.NotSaid,
            StripReply.WithoutStrip(StripOutcome.NotPutOn));
        var link = new ResourceLinkBlock
        {
            Uri = Address,
            Name = "one",
            Size = _still.Length,
            Meta = reply.WriteMeta()
        };
        return new CallToolResult { Content = [link, new TextContentBlock { Text = "Taken just now." }] };
    }

    /// <inheritdoc />
    public Task<ReadResourceResult> FetchAsync(string address, CancellationToken ending) => Task.FromResult(
        new ReadResourceResult { Contents = [BlobResourceContents.FromBytes(_still, address, "image/jpeg")] });

    /// <inheritdoc />
    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _steps);
        var photo = _now!;
        // The short question asks how many there are in these words, and the full one never does.
        var isCount = messages.Any(message => message.Text.Contains("how many people are in the whole photo",
            StringComparison.Ordinal));
        await WaitUntilAsync(isCount ? photo.Counted : photo.Read, cancellationToken);
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, isCount ? photo.CountForm : photo.StoryForm));
    }

    /// <summary>The reader never asks for an answer in pieces.</summary>
    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    /// <summary>It holds nothing to let go.</summary>
    public void Dispose()
    {
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task WaitUntilAsync(string time, CancellationToken ending)
    {
        var wait = At(time) - clock.GetUtcNow();
        if (wait > TimeSpan.Zero) await Task.Delay(wait, clock, ending);
        // Off the thread that moves the clock, and it keeps its own thread, as real work does.
        if (WorksFor > TimeSpan.Zero) await Task.Run(() => Thread.Sleep(WorksFor), ending);
        Interlocked.Increment(ref _steps);
    }
}
