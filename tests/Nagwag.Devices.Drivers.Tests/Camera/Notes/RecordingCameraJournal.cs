using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Notes;

/// <summary>
/// A journal that keeps every note the camera's driver sent it, in order, and can be made to throw or to hang after
/// keeping each, as a program's journal that goes wrong.
/// </summary>
internal sealed class RecordingCameraJournal : ICameraJournal
{
    /// <summary>How long real time is given for the notes that were made to be written.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly Lock _gate = new();
    private readonly List<CameraNote> _notes = [];
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private CameraDriver? _driver;
    private volatile bool _throws;
    private volatile bool _hangs;

    /// <summary>
    /// Every note the driver has made so far, waited for, since it is written a moment after what it tells of. A
    /// journal that hangs gives those it was given, and the test waits for more itself.
    /// </summary>
    public IReadOnlyList<CameraNote> Notes
    {
        get
        {
            WaitUntilAllAreWritten();
            lock (_gate)
                return [.. _notes];
        }
    }

    /// <summary>The finding of every note the driver has made so far, waited for in the same way.</summary>
    public IReadOnlyList<CameraFinding> Findings => [.. Notes.Select(note => note.Finding)];

    /// <summary>What a test does as each note is told, once it is kept and outside the journal's own lock.</summary>
    public Action<CameraNote> WhenTold { get; set; } = _ => { };

    /// <summary>
    /// Knows whose journal this is, which it must before anybody reads its notes: the last driver it was given to.
    /// </summary>
    public void Follow(CameraDriver driver) => _driver = driver;

    /// <summary>Makes every write from now on throw, after it keeps its note.</summary>
    public void Break() => _throws = true;

    /// <summary>
    /// Makes every write from now on hold its caller's thread, after it keeps its note, until the test lets it go.
    /// </summary>
    public void Hang() => _hangs = true;

    /// <summary>Lets every write go that hangs, and lets none hang any more.</summary>
    public void LetGo()
    {
        _hangs = false;
        _letGo.TrySetResult();
    }

    /// <summary>Keeps the note, does what the test does then, and hangs or throws if the journal was made to.</summary>
    public void Write(CameraNote note)
    {
        lock (_gate)
            _notes.Add(note);
        WhenTold(note);
        if (_hangs) _letGo.Task.Wait();
        if (_throws) throw new InvalidOperationException();
    }

    /// <summary>Waits until no note of the driver's waits any more, failing if one still does in real time.</summary>
    private void WaitUntilAllAreWritten()
    {
        Assert.That(_driver, Is.Not.Null, "nobody said whose journal this is");
        if (_hangs) return;
        Assert.That(_driver!.NotesWritten.Wait(Patience), Is.True, "the driver's notes were never all written");
    }
}
