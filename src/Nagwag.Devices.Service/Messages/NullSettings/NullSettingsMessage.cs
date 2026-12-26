using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.NullSettings.Holes;

namespace Nagwag.Devices.Service.Messages.NullSettings;

/// <summary>Why a setting that holds nothing was refused as the service started.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum NullSettingsMessage
{
    [Description("""
        The setting {Key} holds nothing: it is null or an empty object. .NET would read that as zero or as the first
        choice, never as the default, so the device service did not start. Give it a value, or leave it out for its
        default.
        """)]
    [Holes(typeof(NullSettingHoles))]
    NullSetting
}
