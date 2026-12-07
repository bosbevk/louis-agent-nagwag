using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Devices.Service.Control.Work.Failures;

/// <summary>
/// The code a failed work is held with, by where it failed: the head's turn, or anywhere else in the controller's own
/// work. Never by the exception's type, which says nothing of where it came from.
/// </summary>
public static class WorkFailures
{
    /// <summary>The code for this failure of the controller's own work.</summary>
    public static WorkFailure Of(Exception failure) =>
        failure is HeadTurnFailedException ? WorkFailure.CameraOperationFailed : WorkFailure.ControllerWorkFailed;

    /// <summary>
    /// The failure the log tells: the driver's own inside the head's turn, since that wrapper says nothing of its own,
    /// and any other as it is.
    /// </summary>
    public static Exception Cause(Exception failure) =>
        failure is HeadTurnFailedException { InnerException: { } driver } ? driver : failure;
}
