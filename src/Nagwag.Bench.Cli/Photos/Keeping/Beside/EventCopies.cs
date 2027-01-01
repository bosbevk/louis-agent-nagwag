using Nagwag.Bench.Cli.Photos.Keeping.Failures;
using Nagwag.Bench.Cli.Photos.Keeping.Finding.Pictures;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Late;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Storage.Closing;

namespace Nagwag.Bench.Cli.Photos.Keeping.Beside;

/// <summary>
/// Keeps the film strips and the copies with boxes beside an event's photos. The photos go first, so it takes no place
/// in their queue, and on a disk that is nearly full it leaves the last room to them.
/// </summary>
/// <remarks>
/// Producer and consumer, with a worker of its own. That one runs below everything else on the computer, so neither a
/// photo nor a look ever waits for it.
/// </remarks>
internal sealed class EventCopies : IAsyncDisposable
{
    /// <summary>What has to stay free on the disk for the photos: over a thousand of them.</summary>
    public const long LeastFree = 1024 * 1024 * 1024;

    /// <summary>The most strips that wait, so a slow disk never fills the memory.</summary>
    private const int MostStrips = 8;

    /// <summary>The longest the program's end waits for what is still to be written.</summary>
    private static readonly TimeSpan LongestEnd = TimeSpan.FromSeconds(3);

    /// <summary>The longest it then waits for the one in hand, so that one isn't left half written.</summary>
    private static readonly TimeSpan LastOne = TimeSpan.FromSeconds(1);

    private readonly EventShelf _shelf;
    private readonly Action<Exception> _report;
    private readonly Lock _gate = new();
    private readonly Queue<(PhotoFile Newest, ReadOnlyMemory<byte> Strip)> _strips = new();

    /// <summary>The photos to draw on, in their order, and the newest that is known of each.</summary>
    private readonly Queue<PhotoFile> _toDraw = new();

    private readonly Dictionary<PhotoFile, KeptPhoto> _known = [];

    /// <summary>One for each thing that waits, and one more at the end.</summary>
    private readonly SemaphoreSlim _ready = new(0);

    private readonly TaskCompletionSource _done = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile bool _isOver;

    /// <summary>Opens it, with nothing to do yet.</summary>
    /// <param name="shelf">What holds all events to their room.</param>
    /// <param name="report">Gets what went wrong with one. The person isn't told, since no photo is lost.</param>
    public EventCopies(EventShelf shelf, Action<Exception> report)
    {
        (_shelf, _report) = (shelf, report);
        var worker = new Thread(Work)
        {
            IsBackground = true,
            Priority = ThreadPriority.BelowNormal
        };
        // It lives as long as the program, so it is no part of the work of whoever opens this.
        worker.UnsafeStart();
    }

    /// <summary>Gives the bytes that are free on the disk of this folder, which a test may say.</summary>
    public Func<string, long> FindFree { get; init; } = ReadFree;

    /// <summary>Keeps the strip the Looking agent got, by its newest photo, which is on the disk.</summary>
    public void KeepStrip(PhotoFile newest, ReadOnlyMemory<byte> strip)
    {
        if (TryAdd(newest, strip)) _ready.Release();
        else _report(new TimeoutException());
    }

    /// <summary>
    /// Draws the boxes and their words on a copy of this photo, once there is time. While one waits, what is known
    /// later takes its place, so it is drawn once.
    /// </summary>
    /// <param name="file">Where the photo lies.</param>
    /// <param name="photo">What is known of it by now.</param>
    public void Draw(PhotoFile file, KeptPhoto photo)
    {
        lock (_gate)
        {
            var waits = _known.ContainsKey(file);
            _known[file] = photo;
            if (waits) return;

            _toDraw.Enqueue(file);
        }

        _ready.Release();
    }

    /// <summary>Writes what still waits, for a few seconds at most.</summary>
    public async ValueTask DisposeAsync()
    {
        _ready.Release();
        await Task.WhenAny(_done.Task, Task.Delay(LongestEnd));
        _isOver = true;
        await Task.WhenAny(_done.Task, Task.Delay(LastOne));
    }

    private bool TryAdd(PhotoFile newest, ReadOnlyMemory<byte> strip)
    {
        lock (_gate)
        {
            if (_strips.Count >= MostStrips) return false;

            _strips.Enqueue((newest, strip));
            return true;
        }
    }

    /// <summary>Does what waits, one thing after the other. Whatever goes wrong costs that one alone.</summary>
    private void Work()
    {
        while (!_isOver)
        {
            _ready.Wait();
            if (TakeNext() is not { } next) break;

            try
            {
                next();
            }
            catch (Exception failure)
            {
                _report(failure);
            }
        }

        _done.SetResult();
    }

    /// <summary>What is to be done now; none when nothing waits, which is the end.</summary>
    private Action? TakeNext()
    {
        lock (_gate)
        {
            // Strips hold memory while they wait, and a copy can be drawn at any time.
            if (_strips.TryDequeue(out var one))
                return () => Save(one.Newest, paths => paths.Strip(one.Newest.Number), one.Strip.Span);
            if (!_toDraw.TryDequeue(out var file) || !_known.Remove(file, out var photo)) return null;

            return () => SaveCopy(file, photo);
        }
    }

    /// <summary>Writes the copy with boxes. A photo with nothing to draw has none, one of before neither.</summary>
    private void SaveCopy(PhotoFile file, KeptPhoto photo)
    {
        if (KeptSights.Of(photo) is not { } sight || !File.Exists(file.FullName)) return;

        if (sight.DrawOn(photo.ToPhoto(File.ReadAllBytes(file.FullName))) is { } copy)
            Save(file, paths => paths.WithBoxes(file.Number), copy);
        else if (EventPaths.OfNew(file.Folder).WithBoxes(file.Number) is var before && File.Exists(before))
            File.Delete(before);
    }

    /// <summary>Writes a file that belongs to this photo, unless the photo was cleared away meanwhile.</summary>
    /// <param name="photo">The photo.</param>
    /// <param name="find">Gives the file's path in the event.</param>
    /// <param name="bytes">What stands in it.</param>
    private void Save(PhotoFile photo, Func<EventPaths, string> find, ReadOnlySpan<byte> bytes)
    {
        var paths = EventPaths.OfNew(photo.Folder);
        if (!File.Exists(photo.FullName) || paths.Folders.Any(PrivateFolder.IsLink)) return;
        if (FindFree(photo.Folder) < LeastFree) throw DiskFault.MakeFull();

        var path = find(paths);
        var saving = paths.SavingOf(path);
        // The person may have thrown that one folder away.
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            File.WriteAllBytes(saving, bytes);
            _shelf.TryPut(saving, path, photo.FullName);
        }
        finally
        {
            if (File.Exists(saving)) File.Delete(saving);
            // The event was cleared away in between, and none of its folders may come back.
            if (!File.Exists(photo.FullName)) EventShelf.RemoveEmpty(paths);
        }
    }

    /// <summary>The free bytes; as good as endless for a place that has no drive, such as a shared folder.</summary>
    private static long ReadFree(string folder)
    {
        try
        {
            return new DriveInfo(folder).AvailableFreeSpace;
        }
        catch (ArgumentException)
        {
            return long.MaxValue;
        }
    }
}
