using System.Threading.Channels;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Logging;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Keeping;
using Nagwag.Bench.Cli.Messages.Keeping.Holes;
using Nagwag.Bench.Cli.Photos.Keeping.Failures;
using Nagwag.Bench.Cli.Photos.Keeping.Finding;
using Nagwag.Bench.Cli.Photos.Keeping.Finding.Pictures;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Keeping.Late;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Movements.Recording.Looker;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Bench.Cli.Photos.Keeping;

/// <summary>
/// Keeps the watch's photos, and those a person asks for, on this computer's disk, a folder for each event, and clears
/// the oldest away. All of it happens beside the watch and the chat, so a disk that is slow or full costs photos and
/// never a look.
/// </summary>
/// <remarks>
/// Producer and consumer, over a queue with an end. The watch only puts its photo in the queue, and one worker writes,
/// so no look waits for the disk and the files need no lock. A disk that hangs fills the queue, never the memory.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class KeptPhotos : IPhotoKeeper, IAsyncDisposable
{
    /// <summary>The most photos, readings and scenes that wait for the disk.</summary>
    private const int MostWaiting = 32;

    private const long Gigabyte = 1024 * 1024 * 1024;

    private static readonly TimeSpan CleanEvery = TimeSpan.FromHours(1);

    /// <summary>The longest the program's end waits for what is still to be written.</summary>
    private static readonly TimeSpan LongestEnd = TimeSpan.FromSeconds(5);

    private readonly KeptPhotosOptions _options;
    private readonly string _root;
    private readonly (string Looking, string Manager) _models;
    private readonly TimeProvider _clock;
    private readonly EventShelf _shelf;
    private readonly ITimer _cleaning;
    private readonly Task _working;

    private readonly Channel<Action> _waiting =
        Channel.CreateBounded<Action>(new BoundedChannelOptions(MostWaiting) { SingleReader = true });

    /// <summary>The event that is being written, and its folder. Only the worker touches either.</summary>
    private (DateTimeOffset At, EventFolder Folder)? _open;

    private readonly FaultLines _faults;
    private readonly JudgedEvents _judged;
    private readonly ITimer _judging;

    /// <summary>1 while the queue has a place that only wakes the worker.</summary>
    private int _isWoken;

    private readonly PhotoFiles _files = new();

    /// <summary>Opens it and clears away what is too old. No folder is made before the first photo.</summary>
    /// <param name="options">Where they are kept, how long and how much.</param>
    /// <param name="personsFolder">The person's own folder on this computer.</param>
    /// <param name="models">The names of the two agents' models, for the index.</param>
    /// <param name="clock">The time now and the person's zone.</param>
    public KeptPhotos(KeptPhotosOptions options, string personsFolder, (string Looking, string Manager) models,
        TimeProvider clock)
    {
        (_options, _models, _clock) = (options, models, clock);
        _root = options.FindFolder(personsFolder);
        _shelf = new EventShelf(_root, TimeSpan.FromDays(options.Days), options.Gigabytes * Gigabyte, clock);
        (_faults, _judged) = (new FaultLines(_root, () => FindLog()),
            new JudgedEvents(options.OnlyPeopleCarsAnimals, clock, () => FindLog()));
        _working = Task.Run(WorkAsync);
        _cleaning = clock.CreateTimer(_ => _waiting.Writer.TryWrite(Clean), null, TimeSpan.Zero, CleanEvery);
        _judging = clock.CreateTimer(_ => _waiting.Writer.TryWrite(() => JudgeOver(isTheEnd: false)), null,
            JudgedEvents.LookEvery, JudgedEvents.LookEvery);
    }

    /// <summary>Where the one line goes that says photos can't be kept.</summary>
    public Action<string>? Say
    {
        set => _faults.Say = value;
    }

    /// <summary>Gives the log. It is asked for each line, since the chat opens its log after this has begun.</summary>
    public Func<ILogger> FindLog { get; init; } = AgentLogging.For<KeptPhotos>;

    /// <inheritdoc />
    public Task<LossCause?> KeepAsync(PhotoEvent during, EyePhoto photo)
    {
        var kept = new TaskCompletionSource<LossCause?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _files.Expect(photo);
        if (Queue(() => Write(during, photo, kept))) return kept.Task;

        _files.NoteLost(photo);
        return Task.FromResult<LossCause?>(LossCause.DiskSlow);
    }

    /// <inheritdoc />
    public string? FindFile(EyePhoto photo) => _files.Find(photo);

    /// <inheritdoc />
    public void NoteFound(EyePhoto photo, FoundInPhoto found)
    {
        _files.Add(photo, new LateNote(found, Looker: null));
        // Many at once take one place in the queue together, so they push no photo out. With a full one the worker is
        // awake anyway.
        if (Interlocked.Exchange(ref _isWoken, 1) == 0 && !_waiting.Writer.TryWrite(NoteAwake)) NoteAwake();
    }

    /// <summary>The worker is awake, and takes what is ready after this. What comes later wakes it again.</summary>
    private void NoteAwake() => Interlocked.Exchange(ref _isWoken, 0);

    /// <inheritdoc />
    public void NoteLost(PhotoEvent during, IReadOnlyList<PhotoLoss> losses) => Queue(() =>
    {
        // An event with no photo on the disk has no folder either, and then only the log and the chat tell.
        if (_open is { } open && open.At == during.At) open.Folder.NoteLost(losses);
    });

    /// <inheritdoc />
    public void NoteRead(WatchPhotoRead read)
    {
        // The photo itself isn't held on to while this waits.
        var capture = read.Photo.CaptureSequence;
        var reading = read.HasNoReading ? null : KeptReading.Of(read, _clock.GetUtcNow());
        // Each photo of a set hears of it in its own event.
        if (LookerSays.Of(read) is { } says)
            foreach (var photo in (read.Action?.Prior ?? []).Select(frame => frame.Photo).Append(read.Photo))
                _files.Add(photo, new LateNote(Found: null, says));
        Queue(() => _open?.Folder.Note(capture, reading, read.Found));
    }

    /// <inheritdoc />
    public void NoteTold(ToldLine line)
    {
        var capture = line.Photo?.CaptureSequence;
        var told = new KeptLine(line.At, line.Sentence, line.InFull, null) { IsAside = line.IsAside };
        Queue(() =>
        {
            // Without a photo only its time says which event it is about.
            if (_open is { } open && (capture is not null || line.At >= open.At)) open.Folder.NoteTold(told, capture);
        });
    }

    /// <inheritdoc />
    public void KeepScene(PhotoScene scene) => Queue(() => _open?.Folder.KeepScene(scene));

    /// <inheritdoc />
    public IKeptEvents Events => new KeptEvents(_root, _clock);

    /// <inheritdoc />
    public IKeptPictures Pictures => new KeptPictures(_root, _clock)
    {
        KeepNote = (place, number, note) => Queue(() => Change(place.Path, kept => kept.With([(number, note)])))
    };

    /// <summary>Where they are kept, for how long and how much, in the one line the chat starts with.</summary>
    public string Describe()
    {
        var kept = new KeptInHoles(_root, _options.Days == 1 ? "1 day" : $"{_options.Days} days", _options.Gigabytes);
        return MessageText.Format(KeepingUserText.KeptIn, kept);
    }

    /// <summary>
    /// Changes the index of an earlier event, or of the one that goes on, whose folder writes its own. One that was
    /// cleared away gets nothing.
    /// </summary>
    private void Change(string folder, Func<KeptEvent, KeptEvent?> change)
    {
        if (_open is { } open && Path.GetFullPath(open.Folder.Path) == Path.GetFullPath(folder))
            open.Folder.Change(change);
        else EventFolder.ChangeEarlier(folder, change);
    }

    /// <summary>Writes what still waits, for a few seconds at most.</summary>
    public async ValueTask DisposeAsync()
    {
        // Nobody is there to read it any more.
        Say = null;
        await _cleaning.DisposeAsync();
        await _judging.DisposeAsync();
        _waiting.Writer.TryComplete();
        await Task.WhenAny(_working, Task.Delay(LongestEnd));
    }

    /// <summary>Leaves this for the worker. False when too much waits already.</summary>
    private bool Queue(Action work)
    {
        if (_waiting.Writer.TryWrite(work)) return true;

        _faults.TellOnce();
        return false;
    }

    /// <summary>Does what waits, one thing after the other. Whatever goes wrong costs that one alone.</summary>
    private async Task WorkAsync()
    {
        await foreach (var work in _waiting.Reader.ReadAllAsync())
        {
            Try(work);
            foreach (var notes in _files.TakeReady())
            {
                _judged.NoteChange(notes.Key);
                if (!Try(() => Change(notes.Key, kept => kept.With(notes)))) _files.PutBack(notes);
            }
        }

        // Nothing comes any more, so every event is over.
        JudgeOver(isTheEnd: true);
    }

    /// <summary>Does this, and says whether it went well.</summary>
    private bool Try(Action work)
    {
        try
        {
            work();
            return true;
        }
        catch (Exception failure)
        {
            _faults.Log(KeepingLogMessage.NotWritten, failure);
            _faults.TellOnce();
            return false;
        }
    }

    /// <summary>Writes this photo, and answers whoever waits for it either way.</summary>
    private void Write(PhotoEvent during, EyePhoto photo, TaskCompletionSource<LossCause?> kept)
    {
        try
        {
            Write(during, photo);
            kept.SetResult(null);
        }
        catch (Exception failure)
        {
            _files.NoteLost(photo);
            kept.SetResult(DiskFault.FindCause(failure));
            throw;
        }
    }

    private void Write(PhotoEvent during, EyePhoto photo)
    {
        if (_open is not { } open || open.At != during.At || open.Folder.IsOver) _open = null;
        // A visit that fills all the room by itself goes on in a new folder, and its oldest photos make way.
        if (!_shelf.TryMakeRoom(photo.Jpeg.Length, _open?.Folder.Path))
        {
            _open = null;
            if (!_shelf.TryMakeRoom(photo.Jpeg.Length, open: null)) throw DiskFault.MakeFull();
        }

        _open ??= (during.At, EventFolder.Create(_root,
            new KeptEvent(during.At, during.By, _models.Looking, _models.Manager, []) { Told = [] },
            _clock));
        var folder = _open.Value.Folder;
        _files.NoteWritten(photo, folder.Path, folder.Add(photo, during));
        _judged.NoteChange(folder.Path);
    }

    /// <summary>Clears the oldest away. One that can't be now is tried again in an hour.</summary>
    private void Clean()
    {
        try
        {
            _shelf.Clean(_open?.Folder.Path);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // The folder can't be looked into. Nothing is lost by that, and a photo that can't be kept says so itself.
            _faults.Log(KeepingLogMessage.NotCleared, failure);
        }
    }

    /// <summary>Has the events that are over judged, each in its own folder.</summary>
    private void JudgeOver(bool isTheEnd) =>
        _judged.JudgeOver(isTheEnd, (folder, judge) => Try(() => Change(folder, judge)));
}
