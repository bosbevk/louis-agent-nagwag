using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Signs;

namespace Nagwag.Bench.Cli.Messages.Awake;

/// <summary>The short lines that tell the person the watching goes on.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SignUserText
{
    [Description("Still looking. {Who} is there, nothing new.")]
    [Holes(typeof(WhoHoles))]
    OneThere,

    [Description("Still looking. {Who} are there, nothing new.")]
    [Holes(typeof(WhoHoles))]
    ManyThere,

    [Description("Still looking. {Who}, nothing new.")]
    [Holes(typeof(WhoHoles))]
    Placed,

    [Description("Still looking. I see nobody in the photos, but the sensors still notice something.")]
    NobodyThere,

    [Description("Still looking. I can't tell from the photo whether anybody is there, nothing new.")]
    Unclear,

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

    [Description("{Name} on the left")]
    [Holes(typeof(NameHoles))]
    OnTheLeft,

    [Description("{Name} in the middle")]
    [Holes(typeof(NameHoles))]
    InTheMiddle,

    [Description("{Name} on the right")]
    [Holes(typeof(NameHoles))]
    OnTheRight
}
