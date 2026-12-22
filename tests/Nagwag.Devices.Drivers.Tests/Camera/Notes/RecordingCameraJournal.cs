using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Notes;

/// <summary>
/// A journal that keeps every note the camera's driver sent it, in order, and can be made to throw after keeping each,
/// as a program's journal that goes wrong.
/// </summary>
internal sealed class RecordingCameraJournal : ICameraJournal
{
    private readonly Lock _gate = new();
    private readonly List<CameraNote> _notes = [];
    private volatile bool _throws;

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

    /// <summary>Makes every write from now on throw, after it keeps its note.</summary>
    public void Break() => _throws = true;

    /// <summary>Keeps the note, then throws if the journal was broken.</summary>
    public void Write(CameraNote note)
    {
        lock (_gate)
            _notes.Add(note);
        if (_throws) throw new InvalidOperationException();
    }
}
