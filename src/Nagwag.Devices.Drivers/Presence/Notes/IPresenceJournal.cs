namespace Nagwag.Devices.Drivers.Presence.Notes;

/// <summary>
/// Where the presence sensor's driver sends what its watch over each part found; the program behind it writes it in
/// its own words. The notes come one at a time, on a thread that is the journal's alone.
/// </summary>
/// <remarks>
/// Observer: the driver says what happened and never how it reads, so it holds no message text. A journal that throws
/// or hangs changes nothing the sensors do, but one that is too slow loses notes.
/// </remarks>
public interface IPresenceJournal
{
    /// <summary>Keeps one note.</summary>
    void Write(PresenceNote note);
}
