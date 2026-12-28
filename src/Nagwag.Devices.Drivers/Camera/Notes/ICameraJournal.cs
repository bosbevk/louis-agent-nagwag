namespace Nagwag.Devices.Drivers.Camera.Notes;

/// <summary>
/// Where the camera's driver sends what it found; the program behind it writes it in its own words. The notes come one
/// at a time, on a thread that is the journal's alone.
/// </summary>
/// <remarks>
/// Observer: the driver says what happened and never how it reads, so it holds no message text. A journal that throws
/// or hangs changes nothing the camera does, but one that is too slow loses notes.
/// </remarks>
public interface ICameraJournal
{
    /// <summary>Keeps one note.</summary>
    void Write(CameraNote note);
}
