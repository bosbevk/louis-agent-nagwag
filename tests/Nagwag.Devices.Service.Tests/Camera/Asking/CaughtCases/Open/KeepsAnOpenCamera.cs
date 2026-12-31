using Nagwag.Devices.Contract.Camera.Open;

namespace Nagwag.Devices.Service.Tests.Camera.Asking.CaughtCases.Open;

/// <summary>A caught case, never made: it keeps a hold on a camera that somebody else opened.</summary>
internal sealed class KeepsAnOpenCamera(IOpenCamera held)
{
    /// <summary>Whether that hold is over.</summary>
    public bool IsOver => held.Ended.IsCompleted;
}
