using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Start.Holes;

namespace Nagwag.Devices.Service.Messages.Start;

/// <summary>Why the device service refused to start, or stopped as it started, read by whoever runs it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum DeviceServiceStartMessage
{
    [Description("""
        The device service was built with no part to serve. Give it at least one, a camera, a presence sensor, a heat
        sensor or a speaker, before Build, so it did not start.
        """)]
    NoParts,

    [Description("""
        The setting {Key} would give the device service an address of its own. It listens on the loopback address
        only, written in its code, until N2.4 brings the token check, so it did not start.
        """)]
    [Holes(typeof(OpeningSettingHoles))]
    OpeningSetting,

    [Description("""
        The device service was listening on {Address}, which is not the loopback address. It listens on the loopback
        address only until N2.4 brings the token check, so it stopped.
        """)]
    [Holes(typeof(AddressNotLoopbackHoles))]
    AddressNotLoopback,

    [Description("""
        The device service could not tell which addresses it was listening on, so it can't show they are loopback
        only. It listens on the loopback address only until N2.4 brings the token check, so it stopped.
        """)]
    NoAddressToCheck,

    [Description("""
        The camera's range in the settings, Camera:MinDegrees {MinDegrees} to Camera:MaxDegrees {MaxDegrees}, must
        run from a lower angle to a higher one, so the device service did not start.
        """)]
    [Holes(typeof(CameraRangeBackwardsHoles))]
    CameraRangeBackwards,

    [Description("""
        The camera's range in the settings, {MinDegrees} to {MaxDegrees} degrees, reaches past what the camera can
        turn, {ReachMinDegrees} to {ReachMaxDegrees}. The settings may only narrow it, so the device service did not
        start.
        """)]
    [Holes(typeof(CameraRangeBeyondReachHoles))]
    CameraRangeBeyondReach,

    [Description("""
        The device's id in the settings, Device:Id "{Id}", must be a plain name: lowercase letters, digits and
        hyphens, at most 63, not starting or ending with a hyphen. So the device service did not start.
        """)]
    [Holes(typeof(DeviceIdNotPlainHoles))]
    DeviceIdNotPlain
}
