using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Settings.Ranges.Holes;

namespace Nagwag.Devices.Service.Messages.Settings.Ranges;

/// <summary>Why a setting outside its range stopped the start, read by whoever runs the device service.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum RangeMessage
{
    [Description("{Key} is outside its range: it may be from {Least} to {Most}.")]
    [Holes(typeof(SettingOutsideRangeHoles))]
    SettingOutsideRange,

    [Description("{Key} is outside its range: for now it may only be {Only}.")]
    [Holes(typeof(SettingNotItsOnlyValueHoles))]
    SettingNotItsOnlyValue
}
