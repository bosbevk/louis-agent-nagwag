using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Notes;

/// <summary>
/// A journal that keeps every note the camera's driver sent it, in order, and can be made to throw or to hang after
/// keeping each, as a program's journal that goes wrong.
/// </summary>
internal sealed class RecordingCameraJournal : ICameraJournal
{
    private readonly Lock _gate = new();
    private readonly List<CameraNote> _notes = [];
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile bool _throws;
    private volatile bool _hangs;

    /// <summary>Every note kept so far.</summary>
    public IReadOnlyList<CameraNote> Notes
    {
        get
        {
            lock (_gate)
                return [.. _notes];
        }
    }

    /// <summary>The finding of every note kept so far.</summary>
    public IReadOnlyList<CameraFinding> Findings => [.. Notes.Select(note => note.Finding)];

    /// <summary>What a test does as each note is told, once it is kept and outside the journal's own lock.</summary>
    public Action<CameraNote> WhenTold { get; set; } = _ => { };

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
}
