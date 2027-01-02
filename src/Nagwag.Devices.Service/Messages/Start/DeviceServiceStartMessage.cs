using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Start.Holes;

namespace Nagwag.Devices.Service.Messages.Start;

/// <summary>
/// What the device service tells whoever runs it as it starts, and why it refused to start or stopped as it started.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum DeviceServiceStartMessage
{
    [Description("""
        The device service was built without its {Part}, which the device needs, so it did not start. Give the part
        before Build.
        """)]
    [Holes(typeof(RequiredPartMissingHoles))]
    RequiredPartMissing,

    [Description("""
        The device service was built with none of {Parts}, and the device needs one of them, so it did not start. Give
        one before Build.
        """)]
    [Holes(typeof(RequiredCapabilityMissingHoles))]
    RequiredCapabilityMissing,

    [Description("""
        The device service was given a camera but no event flow, which the camera reads its events' outcomes and the
        alert's controls from, so it did not start. Give the flow before Build.
        """)]
    EventFlowMissing,

    [Description("""
        The device's health was given drivers that don't match its parts: each driver is there and answers for parts
        of its own, none of them answered for by two, and only parts its profile watches. So it did not start.
        """)]
    SourcesDontMatch,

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

    [Description("The device service is starting with these parts pretend: {PretendParts}.")]
    [Holes(typeof(PartsPretendHoles))]
    PartsPretend,

    [Description("The device service is starting with no part pretend.")]
    NoPartsPretend,

    [Description("This Eye has no motors, so it offers no turning.")]
    NoMotors,

    [Description("""
        Bench:PicturesInWatching is on: any caller, the AI too, may take a picture while the camera watches, until it is
        turned off and the service restarted.
        """)]
    PicturesInWatchingOn,

    [Description("Bench:PicturesInWatching is on, but a real motor is fitted, so it opens nothing.")]
    PicturesInWatchingWithAMotor,

    [Description("Bench:PicturesInWatching is on, but the event flow isn't the pretend one, so it opens nothing.")]
    PicturesInWatchingBesideThisFlow,

    [Description("""
        Bench:PicturesInWatching can't be read as true or false, or a setting gives a value, a null or an empty object
        where the whole Bench section belongs, so it counts as off.
        """)]
    PicturesInWatchingUnreadable,

    [Description("""
        CameraStill:UsualPicturesSearchForFocus is on: a photo that is asked for looks for focus inside its usual time,
        so it may be sharp on the wrong thing, or soft in the dark, and the Eye may notice less.
        """)]
    UsualPicturesSearchForFocus,

    [Description("""
        CameraStill:UsualPicturesSearchForFocus is on, but this camera can be kept open, so it does nothing: every photo
        is taken with the lens held.
        """)]
    UsualPicturesSearchBesideOpenCamera,

    [Description("""
        CameraFeed:KeepOpen is on: the camera can be kept open, so its program may go on running between photos.
        """)]
    CameraKeptOpen,

    [Description("""
        CameraFeed:FastPhotos is on: while a program asks for it, and the device's own sensors noticed something, the
        camera takes a photo every half second, and the device keeps those photos in memory for a short while.
        """)]
    FastPhotosOn,

    [Description("""
        CameraFeed:AlwaysOn is on: the camera stays open also when no sensor noticed anything, for as long as its heat
        allows. Only what the sensors notice has photos kept and sent.
        """)]
    AlwaysOn,

    [Description("""
        The device service was given real drivers for these parts: {Parts}, with an event flow that isn't the pretend
        one. Until N2.2.1.8, a real part runs only beside the pretend flow, where nothing it says, or fails to say,
        reaches a house, so it did not start.
        """)]
    [Holes(typeof(RealPartsWithoutPretendFlowHoles))]
    RealPartsWithoutPretendFlow,

    [Description("""
        The device service was given a camera that can stay open, together with the real sensors. Until N2.10's step 6g,
        somebody who keeps asking for photos could take the one meant for a person who just moved, so it did not start.
        Set the camera to single photos. For a short try the sensors may be pretend, but then the Eye notices nobody.
        """)]
    OpenCameraBesideRealSensors,

    [Description("""
        The setting CameraFeed:FastPhotos is on with the device's own camera, but its presence sensors aren't its own
        real ones. A watch may open that camera only after the device's own sensors noticed something, so the device
        service did not start. Set Composition:Presence to Real, or turn CameraFeed:FastPhotos off.
        """)]
    FastPhotosWithoutOwnSensors,

    [Description("""
        The setting Composition:Camera is there but blank, so it names no camera driver and the device service did not
        start. Give Pretend or Real, or leave the setting out for Pretend.
        """)]
    CameraSettingBlank,

    [Description("""
        The setting Composition:Presence is there but blank, so it names no presence driver and the device service did
        not start. Give Pretend or Real, or leave the setting out for Pretend.
        """)]
    PresenceSettingBlank,

    [Description("""
        The setting Composition:Head is there but blank, so it doesn't say what head the camera sits on and the device
        service did not start. Give Pretend or None, or leave the setting out for Pretend.
        """)]
    HeadSettingBlank,

    [Description("""
        Composition:Camera is Real, and the real camera has no motors, but Composition:Head is Pretend, which it also is
        when it is left out. So the device service did not start. Set Composition:Head to None.
        """)]
    RealCameraWithAHead,

    [Description("""
        The device was put together without motors, as Composition:Head at None asks, but its camera can turn, so the
        device service did not start. Give it a camera without motors, or set Composition:Head to Pretend.
        """)]
    TurningCameraWithoutAHead,

    [Description("""
        The device was put together to turn, as Composition:Head at Pretend asks, but its camera has no motors, so the
        device service did not start. Give it a camera that turns, or set Composition:Head to None.
        """)]
    FixedCameraWithAHead,

    [Description("""
        The setting CameraStill:Mounting is there but blank, so it does not say how the camera sits and the device
        service did not start. Give Upright or UpsideDown, or leave the setting out for Upright.
        """)]
    MountingSettingBlank
}
