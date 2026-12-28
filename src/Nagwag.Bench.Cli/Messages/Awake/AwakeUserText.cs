using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes;

namespace Nagwag.Bench.Cli.Messages.Awake;

/// <summary>What the person reads of the AI that is woken for what the sensors notice.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum AwakeUserText
{
    [Description("When the sensors notice something, one new picture goes to {Model} by itself, and I tell you " +
                 "what's there.")]
    [Holes(typeof(WakingHoles))]
    Wakes,

    [Description("When the sensors notice something, {Model} tells you, but it can't look until you turn on " +
                 "Pictures:GoToClaude.")]
    [Holes(typeof(BlindWakingHoles))]
    WakesWithoutLooking,

    [Description("{At}  {Said}")]
    [Holes(typeof(ToldHoles))]
    Told,

    [Description("{At}  {Said} Want to see it?")]
    [Holes(typeof(ToldHoles))]
    ToldWithPhoto,

    [Description("{At}  {Said} Want to see it? Say yes, or show me later.")]
    [Holes(typeof(ToldHoles))]
    ToldWithFirstPhoto,

    [Description("{At}  {Reason}")]
    [Holes(typeof(NoLookHoles))]
    CantTell,

    [Description("{Reason} It says: \"{Said}\"")]
    [Holes(typeof(EyeSaidHoles))]
    EyeSaid,

    [Description("I can't look again until {Until}. The sensors still notice.")]
    [Holes(typeof(UntilHoles))]
    HourFull,

    [Description("We were busy here, so I didn't look. Have a look yourself.")]
    PersonBusy,

    [Description("I don't look by myself with this camera yet. Ask me for a photo.")]
    RealCamera,

    [Description("I can't reach the Eye. Check that it's on.")]
    EyeAway,

    [Description("The camera was busy, so I didn't see it. Have a look yourself.")]
    CameraBusy,

    [Description("The camera wouldn't take a photo.")]
    Refused,

    [Description("No photo came. Check the camera.")]
    NoPhoto,

    [Description("I couldn't make out the photo. Have a look yourself.")]
    NotRead,

    [Description("I couldn't tell what it was. Have a look yourself.")]
    AiFailed,

    [Description("This is a supervised try: for ten minutes a real camera may take these photos too. Then this " +
                 "program ends by itself.")]
    TryBegins,

    [Description("The ten minutes of this supervised try are over, so the program ends here.")]
    TryIsOver
}
