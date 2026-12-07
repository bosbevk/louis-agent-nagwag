using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Health.Reporting;

/// <summary>
/// Where the camera's held work failed, as a code the device owns, with the name it travels by. It never carries an
/// exception's text, which stays in the device's own log.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum WorkFailure
{
    /// <summary>The head's driver failed a turn without naming a part at fault.</summary>
    [WireName("camera_operation_failed")] CameraOperationFailed,

    /// <summary>The controller's own work failed outside a call to a driver.</summary>
    [WireName("controller_work_failed")] ControllerWorkFailed
}
