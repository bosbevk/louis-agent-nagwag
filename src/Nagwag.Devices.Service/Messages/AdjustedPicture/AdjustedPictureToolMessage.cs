using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Answers;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Arguments;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Framing;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Limits;

namespace Nagwag.Devices.Service.Messages.AdjustedPicture;

/// <summary>
/// What a caller hears of a picture with settings of its own, read by the model that asked: why what was asked can't
/// be done, or what the camera says of the picture it took.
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
        picture.width can't be {Width} pixels, only a multiple of {Block}. The nearest are {Below} and {Above}.
        No picture was taken.
        """)]
    [Holes(typeof(WidthNotInBlocksHoles))]
    WidthNotInBlocks,

    [Description("""
        A picture of this part would be {Height} pixels high at that width, and {Most} is the most.
        Ask for a smaller picture.width, or leave it out. No picture was taken.
        """)]
    [Holes(typeof(PictureTooHighHoles))]
    PictureTooHigh,

    [Description("""
        A picture of this part would be {Height} pixels high at that width, and {Least} is the least.
        Ask for a larger picture.width, or leave it out. No picture was taken.
        """)]
    [Holes(typeof(PictureTooLowHoles))]
    PictureTooLow,

    [Description("light.ev can't be {Ev}, only {Least} to {Most}. No picture was taken.")]
    [Holes(typeof(LightPastLimitHoles))]
    LightPastLimit,

    [Description("finish.sharpness can't be {Sharpness}, only {Least} to {Most}. No picture was taken.")]
    [Holes(typeof(SharpnessPastLimitHoles))]
    SharpnessPastLimit,

    [Description("The camera says it found focus, {Distance}. That is no proof that the picture is sharp.")]
    [Holes(typeof(DistanceHoles))]
    FocusFound,

    [Description("""
        The camera says it found focus, at a distance that isn't known. That is no proof that the picture is sharp.
        """)]
    FocusFoundNoDistance,

    [Description("The camera looked for focus and found none in time, so the picture may be blurred.")]
    FocusNotFound,

    [Description("What came of the focus isn't known.")]
    FocusNotSaid,

    [Description("The lens stayed at its usual place, and the camera didn't look for focus.")]
    LensHeld,

    [Description("The lens was sent to focus {Distance}, as asked, and the camera didn't look for focus.")]
    [Holes(typeof(DistanceHoles))]
    LensSet,

    [Description("The lens was sent to the distance asked for. Where it really went isn't known.")]
    LensSetNoDistance,

    [Description("at about {Metres} m")]
    [Holes(typeof(DistanceInMetresHoles))]
    DistanceInMetres,

    [Description("far away")]
    DistanceFar,

    [Description("It shows the whole view.")]
    ShowsAll,

    [Description("""
        It shows a part: {WidthPercent}% of the view's width and {HeightPercent}% of its height,
        starting {LeftPercent}% from the left and {TopPercent}% from the top.
        """)]
    [Holes(typeof(ShowsPartHoles))]
    ShowsPart,

    [Description("How much of the view it shows isn't known.")]
    ShownNotKnown,

    [Description("It is {Width} by {Height} pixels, all of them real.")]
    [Holes(typeof(PixelsAllRealHoles))]
    PixelsAllReal,

    [Description("""
        It is {Width} by {Height} pixels, enlarged from {RealWidth} by {RealHeight} real ones,
        so it has no more detail than those.
        """)]
    [Holes(typeof(PixelsEnlargedHoles))]
    PixelsEnlarged,

    [Description("How many of its pixels are real isn't known.")]
    PixelsNotKnown,

    [Description("It was taken with settings of its own, so it isn't the camera's usual picture.")]
    SettingsOfItsOwn
}
