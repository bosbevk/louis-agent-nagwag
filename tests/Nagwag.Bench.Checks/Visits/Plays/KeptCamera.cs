using System.Collections.Concurrent;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Photos.Asking;
using Nagwag.Pictures.Opening;
using PictureReading = Nagwag.Devices.Contract.Camera.Pictures.Reported.PictureReading;

namespace Nagwag.Bench.Checks.Visits.Plays;

/// <summary>Stands where the Eye's camera would, and gives kept photos, one to an ask, until none is left.</summary>
/// <param name="files">The photos.</param>
internal sealed class KeptCamera(IReadOnlyList<string> files) : IPhotoLine
{
    private const string Address = "nagwag://camera/kept/frames/one";

    private readonly ConcurrentQueue<DateTimeOffset> _given = new();
    private readonly TaskCompletionSource _isEmpty = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private byte[] _still = [];

    /// <summary>Done once somebody asks for a photo after the last, so all before it are finished with.</summary>
    public Task IsEmpty => _isEmpty.Task;

    /// <summary>When each photo was given.</summary>
    public IReadOnlyList<DateTimeOffset> Given => [.. _given];

    /// <inheritdoc />
    public async Task<CallToolResult> AskAsync(CancellationToken ending)
    {
        if (_given.Count == files.Count)
        {
            _isEmpty.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, ending);
        }

        _still = await File.ReadAllBytesAsync(files[_given.Count], ending);
        var now = DateTimeOffset.UtcNow;
        _given.Enqueue(now);
        var link = new ResourceLinkBlock
        {
            Uri = Address,
            Name = "one",
            Size = _still.Length,
            Meta = new FrameReply(now, null, IsAdjusted: false, PictureReading.NotSaid, FindStrip(_still)).WriteMeta()
        };
        return new CallToolResult { Content = [link, new TextContentBlock { Text = "Taken just now." }] };
    }

    /// <inheritdoc />
    public Task<ReadResourceResult> FetchAsync(string address, CancellationToken ending) => Task.FromResult(
        new ReadResourceResult { Contents = [BlobResourceContents.FromBytes(_still, address, "image/jpeg")] });

    /// <inheritdoc />
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>The Eye's photo is 16 by 9, so whatever a kept one is higher is the strip under it.</summary>
    private static StripReply FindStrip(byte[] still)
    {
        if (PictureSize.TryRead(still) is not { } size) return StripReply.WithoutStrip(StripOutcome.NotPutOn);

        var photo = size.Width * 9 / 16;
        return size.Height > photo
            ? new StripReply(StripOutcome.PutOn, size.Height - photo, photo)
            : StripReply.WithoutStrip(StripOutcome.NotPutOn);
    }
}
