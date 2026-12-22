namespace Nagwag.Devices.Drivers.Camera.Notes;

/// <summary>
/// Where the camera's driver sends what it found; the program behind it writes it in its own words. The driver holds
/// no message text and logs nothing itself.
/// </summary>
/// <remarks>
/// Observer: the driver says what happened and never how it reads, so a journal that throws or is slow is the
/// program's to answer for, and the driver sends each note only once it has let its state go.
/// </remarks>
public interface ICameraJournal
{
    /// <summary>Keeps one note.</summary>
    void Write(CameraNote note);
}
