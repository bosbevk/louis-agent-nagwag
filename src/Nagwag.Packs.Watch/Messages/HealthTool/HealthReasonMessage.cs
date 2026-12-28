using System.ComponentModel;

namespace Nagwag.Packs.Watch.Messages.HealthTool;

/// <summary>Why a part of the Eye isn't as it should be, as the AI reads it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum HealthReasonMessage
{
    [Description("not checked yet")] NotCheckedYet,
    [Description("it isn't there")] NotFitted,
    [Description("nothing checks it")] NotMonitored,
    [Description("no program can use it")] NoDriver,
    [Description("it doesn't answer")] NoResponse,
    [Description("what it reads can't be right")] BadReadings,
    [Description("it lost where it points")] PositionLost,
    [Description("it is too hot")] Overheated,
    [Description("nobody can tell how hot it is")] HeatUnread,
    [Description("it can't be switched off")] CannotClose,
    [Description("nobody can see whether the camera is off")] CameraOffUnseen,
    [Description("another program is using it")] InUse,
    [Description("its hardware reports a fault")] HardwareFault,
    [Description("it drew too much current")] OverCurrent,
    [Description("its protection has locked it")] ProtectionLockout,
    [Description("it took too long to answer")] DriverTimedOut
}
