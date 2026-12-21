namespace Nagwag.Devices.Drivers.Presence.Notes;

/// <summary>
/// Where the presence sensor's driver sends what its watch over each part found; the program behind it writes it in
/// its own words. The driver holds no message text and logs nothing itself.
/// </summary>
/// <remarks>
/// Observer: the driver says what happened and never how it reads, so a journal that throws or is slow is the
/// program's to answer for, and the driver sends each note only once it has let its watch go.
/// </remarks>
public interface IPresenceJournal
{
    /// <summary>Keeps one note.</summary>
    void Write(PresenceNote note);
}
