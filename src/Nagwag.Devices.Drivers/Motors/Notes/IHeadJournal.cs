namespace Nagwag.Devices.Drivers.Motors.Notes;

/// <summary>
/// Where the head's driver sends how its start and each turn ended, and each fault found while the head held; the
/// program behind it writes it in its own words. The notes come one at a time, on a thread that is the journal's alone.
/// </summary>
/// <remarks>
/// Observer: the driver says what happened and never how it reads, so it holds no message text. A journal that throws
/// or hangs changes nothing the head does, but one that is too slow loses notes.
/// </remarks>
public interface IHeadJournal
{
    /// <summary>Keeps one note.</summary>
    void Write(HeadNote note);
}
