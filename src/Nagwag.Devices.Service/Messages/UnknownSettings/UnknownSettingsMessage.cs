using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.UnknownSettings.Holes;

namespace Nagwag.Devices.Service.Messages.UnknownSettings;

/// <summary>Why a setting that nothing takes was refused as the service started.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum UnknownSettingsMessage
{
    [Description("""
        No setting takes {Key}, so the device service did not start: what is written there would change nothing and
        say nothing. Check its name and where it stands, or take it out.
        """)]
    [Holes(typeof(UnknownSettingHoles))]
    UnknownSetting
}
