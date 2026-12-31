using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Signs;

namespace Nagwag.Bench.Cli.Messages.Awake;

/// <summary>The short lines that tell the person the watching goes on.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SignUserText
{
    [Description("I looked: {Who}.")]
    [Holes(typeof(WhoHoles))]
    Looked,

    [Description("I looked: I see nobody.")]
    NobodyThere,

    [Description("I looked: I can't tell from the photo whether anybody is there.")]
    Unclear,

    [Description("I still can't see. I'm trying again.")]
    CannotSee,

    [Description("The sensors are quiet now. {Who} was still there at {At}.")]
    [Holes(typeof(WhoAtHoles))]
    QuietOne,

    [Description("The sensors are quiet now. {Who} were still there at {At}.")]
    [Holes(typeof(WhoAtHoles))]
    QuietMany,

    [Description("The sensors are quiet now. I saw nobody in the last photo, at {At}.")]
    [Holes(typeof(PhotoAtHoles))]
    QuietNobody,

    [Description("somebody")]
    Somebody,

    [Description("more than one person")]
    More,

    [Description("on the left")]
    OnTheLeft,

    [Description("in the middle")]
    InTheMiddle,

    [Description("on the right")]
    OnTheRight,

    [Description("{Name}, {Where}")]
    [Holes(typeof(PersonPlaceHoles))]
    Placed,

    [Description("This Eye doesn't take a photo every half second, or that is switched off on it. I go on with " +
                 "single photos.")]
    SinglesNotOffered,

    [Description("The Eye's program is older than mine, so I can't read its photos of every half second. Update the " +
                 "Eye. I go on with single photos.")]
    SinglesOlderEye,

    [Description("The Eye's camera is too warm for a photo every half second. I go on with single photos.")]
    SinglesTooWarm,

    [Description("The Eye can't tell how warm its camera is, so it takes no photo every half second. I go on with " +
                 "single photos.")]
    SinglesWarmthUnread,

    [Description("The Eye doesn't allow a photo every half second now. I go on with single photos.")]
    SinglesNotAllowed,

    [Description("I can't get the Eye's photos of every half second. I go on with single photos.")]
    SinglesEyeLost
}
