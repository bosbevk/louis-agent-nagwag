using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Arguments;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Framing;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Limits;

namespace Nagwag.Devices.Service.Messages.AdjustedPicture;

/// <summary>
/// Why a picture with settings of its own wasn't taken when what was asked can't be read, doesn't belong together or
/// is past a limit, read by the model that asked.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum AdjustedPictureToolMessage
{
    [Description("""
        This tool has no value named "{Sent}". No picture was taken.
        """)]
    [Holes(typeof(NameUnknownHoles))]
    NameUnknown,

    [Description("""
        {Name} has to be {Kind}, not "{Sent}". No picture was taken.
        """)]
    [Holes(typeof(ValueWrongKindHoles))]
    ValueWrongKind,

    [Description("a number")]
    KindNumber,

    [Description("a whole number")]
    KindWholeNumber,

    [Description("a text")]
    KindText,

    [Description("a group of named values")]
    KindGroup,

    [Description("""
        {Name} can't be "{Sent}", only one of: {Choices}. No picture was taken.
        """)]
    [Holes(typeof(ChoiceUnknownHoles))]
    ChoiceUnknown,

    [Description("focus needs a mode, one of: {Choices}. No picture was taken.")]
    [Holes(typeof(ModeMissingHoles))]
    ModeMissing,

    [Description("{Name} doesn't go with the mode {Mode}, only with {RightMode}. No picture was taken.")]
    [Holes(typeof(NotWithThisModeHoles))]
    NotWithThisMode,

    [Description("The mode at_distance needs focus.lens_dioptres. No picture was taken.")]
    LensDistanceMissing,

    [Description("""
        focus.lens_dioptres can't be {Dioptres}, only {Least} to {Most}, which is from far away to {NearestMetres} m.
        No picture was taken.
        """)]
    [Holes(typeof(LensPastLimitHoles))]
    LensPastLimit,

    [Description("{Name} is missing. A part needs its left, top, width and height. No picture was taken.")]
    [Holes(typeof(SideMissingHoles))]
    SideMissing,

    [Description("""
        {Name} reaches outside the view.
        Every value is a share from 0 to 1, and left with width, and top with height, are at most 1 together.
        No picture was taken.
        """)]
    [Holes(typeof(PartOutsideViewHoles))]
    PartOutsideView,

    [Description("""
        {Name} has to be at least {Least} of the view wide and high. It is {Width} by {Height}. No picture was taken.
        """)]
    [Holes(typeof(PartTooSmallHoles))]
    PartTooSmall,

    [Description("picture.width can't be {Width} pixels, only {Least} to {Most}. No picture was taken.")]
    [Holes(typeof(WidthPastLimitHoles))]
    WidthPastLimit,

    [Description("""
        A picture of this part would be {Height} pixels high at that width, and {Most} is the most.
        Ask for a smaller picture.width, or leave it out. No picture was taken.
        """)]
    [Holes(typeof(PictureTooHighHoles))]
    PictureTooHigh,

    [Description("light.ev can't be {Ev}, only {Least} to {Most}. No picture was taken.")]
    [Holes(typeof(LightPastLimitHoles))]
    LightPastLimit,

    [Description("finish.sharpness can't be {Sharpness}, only {Least} to {Most}. No picture was taken.")]
    [Holes(typeof(SharpnessPastLimitHoles))]
    SharpnessPastLimit
}
