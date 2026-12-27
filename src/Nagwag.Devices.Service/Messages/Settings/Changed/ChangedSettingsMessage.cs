using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Settings.Changed.Holes;

namespace Nagwag.Devices.Service.Messages.Settings.Changed;

/// <summary>What the start says of the settings that aren't at their default, by their names alone.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum ChangedSettingsMessage
{
    [Description("Not at their default: {Keys}.")]
    [Holes(typeof(ChangedSettingsHoles))]
    NotAtDefault,

    [Description("Not at their default: none.")]
    NoneChanged
}
