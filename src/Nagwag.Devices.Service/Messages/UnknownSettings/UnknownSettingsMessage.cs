using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.UnknownSettings.Holes;

namespace Nagwag.Devices.Service.Messages.UnknownSettings;

/// <summary>Why a setting that would have filled nothing was refused as the service started.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum UnknownSettingsMessage
{
    [Description("""
        No setting takes {Key}, so the device service did not start: what is written there would change nothing and
        say nothing. Check its name and where it stands, or take it out.
        """)]
    [Holes(typeof(UnknownSettingHoles))]
    UnknownSetting,

    [Description("""
        One value stands at {Key}, where a group of settings belongs, so the device service did not start. An
        environment variable of that name does this too. Take it out, or write the setting under it that was meant.
        """)]
    [Holes(typeof(ValueForAGroupHoles))]
    ValueForAGroup,

    [Description("""
        {Key} can't be read, so the device service did not start. What is written there isn't repeated here, since it
        may be a key pasted in the wrong place. Write a time as "00:00:10", a number with no unit after it, and a
        choice as one of its names.
        """)]
    [Holes(typeof(UnreadableSettingHoles))]
    UnreadableSetting
}
