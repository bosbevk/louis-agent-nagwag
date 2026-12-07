using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Health.Holes;

namespace Nagwag.Devices.Service.Messages.Health;

/// <summary>Why a part's health reads as it does in the register, and what the register logs about a driver.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum HealthMessage
{
    [Description("not checked yet")]
    NotCheckedYet,

    [Description("driver not implemented")]
    DriverNotImplemented,

    [Description("not fitted")]
    NotFitted,

    [Description("""
        A driver reported {Part} failed during a call for {CallParts}, which doesn't hold it, so no part was marked
        down.
        """)]
    [Holes(typeof(FailedPartNotInCallHoles))]
    FailedPartNotInCall
}
