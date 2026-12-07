namespace Nagwag.Devices.Service.Control.Work.Failures;

/// <summary>
/// The head's driver failed a turn without naming a part at fault. It carries the driver's own failure inside it, for
/// the device's log, and says nothing of its own.
/// </summary>
public sealed class HeadTurnFailedException(Exception failure) : Exception(null, failure);
