namespace Nagwag.Devices.Drivers.Motors.Notes;

/// <summary>
/// Where the head's driver sends how its start and each turn ended; the program behind it writes it in its own words.
/// Two notes may come at once.
/// </summary>
/// <remarks>
/// Observer: the driver says what happened and never how it reads, so it holds no message text. A journal that throws
/// changes nothing the head does, and a slow one holds up only the caller whose start or turn it is told of.
/// </remarks>
public interface IHeadJournal
{
    /// <summary>Keeps one note.</summary>
    void Write(HeadNote note);
}
