using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Settings.Holes;
using Nagwag.Devices.Service.Messages.Settings.Holes.Feed;
using Nagwag.Devices.Service.Messages.Settings.Holes.Stills;

namespace Nagwag.Devices.Service.Messages.Settings;

/// <summary>Why a setting the device service checks as it starts was refused, read by whoever runs it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SettingsMessage
{
    [Description("""
        The camera's {Axis} range in the settings, {MinKey} {MinDegrees} to {MaxKey} {MaxDegrees}, must run from a
        lower angle to a higher one, so the device service did not start.
        """)]
    [Holes(typeof(CameraRangeBackwardsHoles))]
    CameraRangeBackwards,

    [Description("""
        The camera's {Axis} range in the settings, {MinKey} {MinDegrees} to {MaxKey} {MaxDegrees}, leaves out 0, the
        home angle the camera was calibrated to and returns to. So the device service did not start.
        """)]
    [Holes(typeof(CameraRangeWithoutHomeHoles))]
    CameraRangeWithoutHome,

    [Description("""
        The camera's {Axis} range in the settings, {MinKey} {MinDegrees} to {MaxKey} {MaxDegrees}, reaches past what
        the camera can move on that axis, {ReachMinDegrees} to {ReachMaxDegrees}. The settings may only narrow it, so
        the device service did not start.
        """)]
    [Holes(typeof(CameraRangeBeyondReachHoles))]
    CameraRangeBeyondReach,

    [Description("""
        The camera's wait {Key} is {Value}, and a wait must be from {Shortest} to {Longest}, the waits the device's
        clock can make, so the device service did not start. A duration is written as hours, minutes and seconds,
        such as "00:00:10".
        """)]
    [Holes(typeof(CameraDeadlineOutsideLimitsHoles))]
    CameraDeadlineOutsideLimits,

    [Description("""
        The still's setting {Key} is outside what the camera's own limits allow, which its driver holds in code and no
        setting changes, so the device service did not start.
        """)]
    [Holes(typeof(StillSettingOutsideLimitsHoles))]
    StillSettingOutsideLimits,

    [Description("""
        The setting {DeadlineKey} is {Deadline}, and the real camera may need up to {Longest} for one still:
        {TimeoutKey}, which is {Timeout}, and then the time a stuck still takes to be cleaned up. The deadline must be
        longer than that, or a working camera would be marked down, so the device service did not start. Raise
        {DeadlineKey} or lower {TimeoutKey}.
        """)]
    [Holes(typeof(StillOutlastsDeadlineHoles))]
    StillOutlastsDeadline,

    [Description("""
        The setting {DeadlineKey} is {Deadline}, and the real camera may need up to {Longest} for its first still: the
        wait for the first reading of how warm the Pi is, then the wait for an older camera program to go, then
        {TimeoutKey}, which is {Timeout}, and then the time a stuck still takes to be cleaned up. The deadline must be
        longer than that, or a working camera would be marked down, so the device service did not start. Raise
        {DeadlineKey} or lower {TimeoutKey}.
        """)]
    [Holes(typeof(FirstStillOutlastsStartHoles))]
    FirstStillOutlastsStart,

    [Description("""
        The setting {DeadlineKey} is {Deadline}, and a real camera's stop may need up to {Longest} for a still under
        way to end, or to be cleaned up if it is stuck, and then for the watch over its heat to end. The deadline must
        be longer than that, or a camera still being cleaned up would be reported as a failed stop, so the device
        service did not start. Raise {DeadlineKey}.
        """)]
    [Holes(typeof(StillOutlastsStopHoles))]
    StillOutlastsStop,

    [Description("""
        The setting {Key} is outside what a camera that is kept open can take, which its driver holds in code and no
        setting changes, so the device service did not start.
        """)]
    [Holes(typeof(FeedSettingOutsideLimitsHoles))]
    FeedSettingOutsideLimits,

    [Description("""
        The setting CameraFeed:FastPhotos is on, and it needs a camera that may be kept open, but CameraFeed:KeepOpen is
        off, so the device service did not start. Turn CameraFeed:KeepOpen on too, or CameraFeed:FastPhotos off.
        """)]
    FastPhotosWithoutKeepOpen,

    [Description("""
        The setting CameraFeed:AlwaysOn is on, and it needs fast photos, but CameraFeed:FastPhotos is off, so the device
        service did not start. Turn CameraFeed:FastPhotos and CameraFeed:KeepOpen on too, or CameraFeed:AlwaysOn off.
        """)]
    AlwaysOnWithoutFastPhotos,

    [Description("""
        The setting CameraFeed:FastPhotos is on, with a camera the device service doesn't know. A watch opens only the
        device's own camera or the pretend one, so the device service did not start. Turn CameraFeed:FastPhotos off, or
        set Composition:Camera to Real or Pretend.
        """)]
    FastPhotosOfAnUnknownCamera,

    [Description("""
        The setting {DeadlineKey} is {Deadline}, and a camera that is kept open may need up to {Longest} to prove
        itself: the wait for the first reading of how warm the Pi is, the wait for an older camera program to go, the
        opening, and the ending of its program. The deadline must be longer than that, or a working camera would be
        marked down, so the device service did not start. Raise {DeadlineKey}.
        """)]
    [Holes(typeof(OpeningOutlastsDeadlineHoles))]
    OpeningOutlastsDeadline,

    [Description("""
        The setting {DeadlineKey} is {Deadline}, and the program of a camera that is kept open may need up to {Longest}
        to end, with the watch over the camera's heat after it. The deadline must be longer than that, or a camera still
        being ended would be reported as a failed stop, so the device service did not start. Raise {DeadlineKey}.
        """)]
    [Holes(typeof(EndingOutlastsStopHoles))]
    EndingOutlastsStop,

    [Description("""
        The device's id in the settings, Device:Id, must be a plain name: lowercase letters, digits and hyphens, at
        most 63, not starting or ending with a hyphen. What is written there isn't one, so the device service did not
        start.
        """)]
    DeviceIdNotPlain,

    [Description("""
        The settings name no area for the camera, Device:Area. It is the siren's board's own id for the area the
        camera watches, and it has no default, so the device service did not start.
        """)]
    AreaMissing,

    [Description("""
        The camera's area in the settings, Device:Area, must be a plain name: lowercase letters, digits and hyphens, at
        most 63, not starting or ending with a hyphen. What is written there isn't one, so the device service did not
        start.
        """)]
    AreaNotPlain
}
