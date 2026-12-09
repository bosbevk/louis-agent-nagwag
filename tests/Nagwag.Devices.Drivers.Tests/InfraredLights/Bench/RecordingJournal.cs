using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;

/// <summary>Keeps every note the driver sends, in order, or throws on each when a test says so.</summary>
public sealed class RecordingJournal : IProtectionJournal
{
    private readonly Lock _gate = new();
    private readonly List<ProtectionNote> _notes = [];

    /// <summary>Whether each note throws instead of being kept.</summary>
    public bool Throws { get; set; }

    /// <summary>Every cause noted so far, in order, as a copy.</summary>
    public IReadOnlyList<ProtectionCause> Causes
    {
        get
        {
            lock (_gate)
                return [.. _notes.Select(note => note.Cause)];
        }
    }

    /// <inheritdoc />
    public void Write(ProtectionNote note)
    {
        if (Throws)
            throw new InvalidOperationException();

        lock (_gate)
            _notes.Add(note);
    }
}
