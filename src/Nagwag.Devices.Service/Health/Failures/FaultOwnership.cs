namespace Nagwag.Devices.Service.Health.Failures;

/// <summary>
/// Whether the part a driver's fault names during a call is one the call was for, whatever that did to its health, or
/// one it wasn't.
/// </summary>
public enum FaultOwnership
{
    OwnedByCall,
    NotInCall
}
