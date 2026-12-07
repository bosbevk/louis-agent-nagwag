using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Health.Failures;

/// <summary>
/// A driver broke its word during a call: it reported a fault for a part the call wasn't for. It is a failure of the
/// call, never a part's, and carries the driver's fault inside it for the device's log alone.
/// </summary>
public sealed class MisnamedPartFaultException(string message, PartFailedException failed)
    : Exception(message, failed);
