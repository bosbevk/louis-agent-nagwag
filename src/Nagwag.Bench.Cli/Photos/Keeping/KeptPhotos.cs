using System.Threading.Channels;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Logging;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Keeping;
using Nagwag.Bench.Cli.Messages.Keeping.Holes;
using Nagwag.Bench.Cli.Photos.Keeping.Beside;
using Nagwag.Bench.Cli.Photos.Keeping.Failures;
using Nagwag.Bench.Cli.Photos.Keeping.Finding;
using Nagwag.Bench.Cli.Photos.Keeping.Finding.Pictures;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Keeping.Late;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Bench.Cli.Photos.Keeping.Sorting;
using Nagwag.Bench.Cli.Photos.Keeping.Writing;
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
    private readonly TimeProvider _clock;
    private readonly EventShelf _shelf;
    private readonly EventCopies _copies;
    private readonly ITimer _cleaning;
    private readonly Task _working;

    private readonly Channel<Action> _waiting =
        Channel.CreateBounded<Action>(new BoundedChannelOptions(MostWaiting) { SingleReader = true });

    /// <summary>The event that is being written. Only the worker touches it.</summary>
    private readonly OpenEvent _open;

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
        (_options, _clock) = (options, clock);
        _root = options.FindFolder(personsFolder);
        _shelf = new EventShelf(_root, TimeSpan.FromDays(options.Days), options.Gigabytes * Gigabyte, clock);
        _faults = new FaultLines(_root, () => FindLog());
        var putAway = new PutAwayPhotos(_shelf, new EmptyPhotos(_root), clock,
            failure => _faults.Log(KeepingLogMessage.NotPutAway, failure));
        _judged = new JudgedEvents(options.OnlyPeopleCarsAnimals, putAway, clock, () => FindLog());
        _copies = new EventCopies(_shelf, failure => _faults.Log(KeepingLogMessage.NotBeside, failure));
        _open = new OpenEvent(_root, _shelf, _copies, models, clock) { KeepsOnlyFinds = options.OnlyPeopleCarsAnimals };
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
    public string? FindFile(EyePhoto photo) => _files.Find(photo)?.FullName;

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
        if (_open.At == during.At) _open.Folder?.NoteLost(losses);
    });

    /// <inheritdoc />
    public void NoteRead(WatchPhotoRead read)
    {
        // The photos themselves aren't held on to while this waits.
        var set = read.ListPhotos().Select(photo => photo with { Jpeg = default }).ToList();
        var (still, strip, found) = (set[^1], read.Action?.Collage, read.Found);
        var reading = read.HasNoReading ? null : KeptReading.Of(read, _clock.GetUtcNow());
        // Each photo of a set hears of it in its own event.
        if (LookerSays.Of(read) is { } says)
            foreach (var photo in set)
                _files.Add(photo, new LateNote(Found: null, says));
        Queue(() =>
        {
            // By now the photo is on the disk, or it never will be and has no strip either.
            if (strip is { } sent && _files.Find(still) is { } file)
            {
                _copies.KeepStrip(file, sent);
                reading = reading!.WithStrip(EventPaths.NameOfStrip(file.Number), _files.FindNumbers(file.Folder, set));
            }

            _open.Note(still.CaptureSequence, reading, found);
        });
    }

    /// <inheritdoc />
    public void NoteTold(ToldLine line)
    {
        var capture = line.Photo?.CaptureSequence;
        var told = new KeptLine(line.At, line.Sentence, line.InFull, null) { IsAside = line.IsAside };
        Queue(() =>
        {
            // Without a photo only its time says which event it is about.
            if (capture is not null || line.At >= _open.At) _open.Folder?.NoteTold(told, capture);
        });
    }

    /// <inheritdoc />
    public void KeepScene(PhotoScene scene) => Queue(() => _open.Folder?.KeepScene(scene));

    /// <inheritdoc />
    public IKeptEvents Events => new KeptEvents(_root, _clock);

    /// <inheritdoc />
    public IKeptPictures Pictures => new KeptPictures(_root, _clock)
    {
        KeepNote = (place, number, note) => Queue(() => _open.NoteLater(place.Path, [(number, note)]))
    };

    /// <summary>Where they are kept, for how long and how much, in the one line the chat starts with.</summary>
    public string Describe()
    {
        var kept = new KeptInHoles(_root, _options.Days == 1 ? "1 day" : $"{_options.Days} days", _options.Gigabytes);
        return MessageText.Format(KeepingUserText.KeptIn, kept);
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
        await _copies.DisposeAsync();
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
                if (!Try(() => _open.NoteLater(notes.Key, notes))) _files.PutBack(notes);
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
            var file = _open.Write(during, photo);
            _files.NoteWritten(photo, file);
            _judged.NoteChange(file.Folder);
            kept.SetResult(null);
        }
        catch (Exception failure)
        {
            _files.NoteLost(photo);
            kept.SetResult(DiskFault.FindCause(failure));
            throw;
        }
    }

    /// <summary>
    /// Finishes what an earlier start left, and clears the oldest away. What can't be done now is tried again in an
    /// hour.
    /// </summary>
    private void Clean()
    {
        try
        {
            _judged.FinishEarlier(_root, _open.Folder?.Path, TryChange);
            _shelf.Clean(_open.Folder?.Path);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // The folder can't be looked into. Nothing is lost by that, and a photo that can't be kept says so itself.
            _faults.Log(KeepingLogMessage.NotCleared, failure);
        }
    }

    /// <summary>Has the events that are over judged, each in its own folder.</summary>
    private void JudgeOver(bool isTheEnd) => _judged.JudgeOver(isTheEnd, TryChange);

    private bool TryChange(string folder, Func<KeptEvent, KeptEvent?> change) =>
        Try(() => _open.Change(folder, change));
}
