using System.Globalization;
using System.Text;
using System.Threading.Channels;
using Nagwag.Bench.Cli.Photos.Recording.Evidence;
using Nagwag.Bench.Cli.Versioning;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Bench.Cli.Photos.Recording;

/// <summary>Writes a person's explicitly requested record of one watch test.</summary>
internal sealed class WatchTestRecording : IAsyncDisposable
{
    private const int MostPending = 8;
    private const int MostReadings = 512;
    private const int MostExplanationRunes = 2048;
    private static readonly TimeSpan DrainTime = TimeSpan.FromSeconds(5);

    private WatchTestIndex _published;
    private readonly WatchTestDestination _destination;
    private readonly int _mostFrames;
    private readonly long _mostBytes;
    private readonly Task _writing;
    private readonly SortedDictionary<long, WatchTestFrame> _frames = [];
    private readonly Channel<WatchPhotoRead> _pending = Channel.CreateBounded<WatchPhotoRead>(
        new BoundedChannelOptions(MostPending) { SingleReader = true });

    private long _imageBytes;
    private int _readingCount;
    private int _status;
    private int _closing;

    private WatchTestRecording(WatchTestDestination destination, BuildStamp build, string model, int frames, long bytes)
    {
        _destination = destination;
        _published = new WatchTestIndex(build, model, [], Status: null);
        _mostFrames = frames;
        _mostBytes = bytes;
        _destination.WriteIndex(_published);
        _writing = Task.Run(WritePendingAsync);
    }

    /// <summary>Where the recordings go.</summary>
    public string Folder => _destination.Folder;

    /// <summary>How far the export got.</summary>
    public WatchTestStatus Status => (WatchTestStatus)Volatile.Read(ref _status);

    /// <summary>Opens a new test folder when the person asked for one.</summary>
    public static WatchTestRecording? Start(string? parent, BuildStamp build, string model, int frames = 200,
        long bytes = 128 * 1024 * 1024)
    {
        if (parent is null) return null;

        try
        {
            var destination = WatchTestDestination.TryOpen(parent);
            return destination is null
                ? null
                : new WatchTestRecording(destination, build, model, frames, bytes);
        }
        catch (Exception fault) when (WatchTestDestination.IsFileFailure(fault))
        {
            return null;
        }
    }

    /// <summary>Queues evidence from a watch reading without waiting for the disk.</summary>
    public void Record(WatchPhotoRead read)
    {
        if (read.Photo.CaptureSequence <= 0 || Status != WatchTestStatus.Complete) return;
        if (read.Action?.Prior.Any(frame => frame.Photo.CaptureSequence <= 0) is true) return;
        if (_pending.Writer.TryWrite(read)) return;

        if (Volatile.Read(ref _closing) == 0) StopAsFull();
    }

    /// <summary>Finishes the recording without holding the chat open indefinitely for a disk.</summary>
    public async ValueTask DisposeAsync()
    {
        Volatile.Write(ref _closing, 1);
        _pending.Writer.TryComplete();
        try
        {
            await _writing.WaitAsync(DrainTime);
        }
        catch (TimeoutException)
        {
            StopForWriteFailure();
        }
    }

    private async Task WritePendingAsync()
    {
        try
        {
            await foreach (var read in _pending.Reader.ReadAllAsync())
            {
                if (Status is WatchTestStatus.WriteFailed) break;
                if (TryWrite(read)) continue;

                StopAsFull();
                break;
            }

            if (Status is not WatchTestStatus.WriteFailed) _destination.WriteIndex(_published with { Status = Status });
        }
        catch (Exception fault) when (WatchTestDestination.IsFileFailure(fault))
        {
            StopForWriteFailure();
            NoteWriteFailure();
        }
        finally
        {
            _pending.Writer.TryComplete();
            while (_pending.Reader.TryRead(out _))
            {
                // Release images that were queued when this run reached its limit.
            }
        }
    }

    private bool TryWrite(WatchPhotoRead read)
    {
        var sequence = read.Photo.CaptureSequence;
        var action = read.Action;
        var earlier = action?.Prior.Select(tile => tile.Photo) ?? [];
        var newPhotos = earlier.Append(read.Photo).DistinctBy(photo => photo.CaptureSequence)
            .Where(photo => !_frames.ContainsKey(photo.CaptureSequence)).ToArray();
        var wanted = _imageBytes + newPhotos.Sum(photo => (long)photo.Jpeg.Length) + (action?.Collage?.Length ?? 0);
        if (_readingCount >= MostReadings || _frames.Count + newPhotos.Length > _mostFrames ||
            wanted > _mostBytes) return false;

        byte[]? marked;
        try
        {
            marked = read.DrawMarkedCopy();
        }
        catch (Exception)
        {
            // The regular viewer also falls back to the original if drawing fails.
            marked = null;
        }

        wanted += marked?.Length ?? 0;
        if (wanted > _mostBytes) return false;

        var images = new List<WatchTestImage>(newPhotos.Length + 2);
        foreach (var photo in newPhotos)
        {
            var original = WatchTestFrame.Of(photo, FileStem(photo) + ".jpg");
            _frames.Add(photo.CaptureSequence, original);
            images.Add(new WatchTestImage(original.Original, photo.Jpeg));
        }

        var frame = _frames[sequence];
        var reading = EvidenceOf(read, frame.Readings.Count + 1, marked, images);
        _frames[sequence] = frame with { Readings = [.. frame.Readings, reading] };
        var next = _published with { Frames = [.. _frames.Values] };
        _destination.WriteEvidence(next, images);
        _published = next;
        _imageBytes = wanted;
        _readingCount++;
        return true;
    }

    /// <summary>The shared filename prefix for one original capture and its readings.</summary>
    private static string FileStem(EyePhoto photo) =>
        photo.CaptureSequence.ToString("D8", CultureInfo.InvariantCulture);

    /// <summary>The reading and files that were added to it, all named from this capture and reading number.</summary>
    private static WatchTestReading EvidenceOf(WatchPhotoRead read, int number, byte[]? marked,
        List<WatchTestImage> images)
    {
        var stem = FormattableString.Invariant($"{FileStem(read.Photo)}-{number:D2}");
        var markedName = marked is null ? null : stem + "-marked.jpg";
        if (marked is not null) images.Add(new WatchTestImage(markedName!, marked));

        var explanation = read.Explanation is null ? null : string.Concat(
            read.Explanation.EnumerateRunes().Take(MostExplanationRunes).Select(rune => rune.ToString()));
        var reading = new WatchTestReading(read.Stage, explanation, read.Count, read.Marks is { All.Count: > 0 },
            markedName)
        {
            Verdict = read.Verdict is { } verdict ? WatchTestVerdict.Of(verdict, MostExplanationRunes) : null
        };
        if (read.Action is not { } action) return reading;

        var collage = action.Collage is null ? null : stem + "-collage.jpg";
        if (action.Collage is { } drawn) images.Add(new WatchTestImage(collage!, drawn));
        var prior = action.Prior.Select(tile => new WatchTestTile(tile.Photo.CaptureSequence, tile.TileNumber));
        return reading with { Action = new WatchTestCollage(collage, [.. prior], action.Failure) };
    }

    private void NoteWriteFailure()
    {
        try
        {
            _destination.WriteIndex(_published with { Status = WatchTestStatus.WriteFailed });
        }
        catch (Exception fault) when (WatchTestDestination.IsFileFailure(fault))
        {
            // The last complete index is still the record when the destination can no longer be written.
        }
    }

    private void StopAsFull()
    {
        Interlocked.CompareExchange(ref _status, (int)WatchTestStatus.Full, (int)WatchTestStatus.Complete);
        _pending.Writer.TryComplete();
    }

    private void StopForWriteFailure()
    {
        Volatile.Write(ref _status, (int)WatchTestStatus.WriteFailed);
        _pending.Writer.TryComplete();
    }
}
