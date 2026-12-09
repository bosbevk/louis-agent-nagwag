namespace Nagwag.Devices.Drivers.InfraredLights.Notes;

/// <summary>
/// Where the lights' driver sends what its protection did; the program behind it writes it in its own words. The
/// driver holds no message text and logs nothing itself.
/// </summary>
/// <remarks>
/// Observer: the driver says what happened and never how it reads, so a journal that throws or is slow is the
/// program's to answer for, and the driver sends each note only once its protection is settled and saved.
/// </remarks>
public interface IProtectionJournal
{
    /// <summary>Keeps one note.</summary>
    void Write(ProtectionNote note);
}
