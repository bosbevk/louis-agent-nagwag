namespace Nagwag.Devices.Contract.Presence;

/// <summary>
/// The radar and the heat sensor that say whether someone is there: the pretend pair, and later the real ones'
/// drivers. Each is read as its own reading, never folded into one verdict.
/// </summary>
public interface IPresenceSensor
{
    /// <summary>Reads both sensors as they are now.</summary>
    Task<PresenceReading> ReadAsync(CancellationToken cancellationToken);
}
