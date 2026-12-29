using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Messages.Holes.Spotter;

namespace Nagwag.Bench.Cli.Messages.Spotter;

/// <summary>What the person reads of the spotter as the program starts: that it is there, or what to mend.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SpotterUserText
{
    [Description("Spotter: RF-DETR, on this computer, free. It is ready, but this version doesn't show it your " +
                 "photos yet.")]
    Ready,

    [Description("My quick check of photos is off: {Why}. I still look at photos as before.")]
    [Holes(typeof(SpotterOffHoles))]
    Off,

    [Description("RF-DETR finds people in photos, and can't talk. Choose another model in Llm:Profile.")]
    CantTalk,

    [Description("""
        {Key} has to name a profile whose Provider is rf-detr. Mend it, or take it away, wherever you set it.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    NotASpotter,

    [Description("""
        {Key} has to be blank: the spotter runs inside this program, so nothing goes to an address. Take it away,
        wherever you set it.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    HasNoAddress,

    [Description("""
        {Key} has to be lower than BoxScore beside it. Mend one of the two, or take both away, wherever you set them.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    FaintNotLower,

    [Description("""
        {Key} has to be a folder's whole path on this computer, or blank for the program's own folder. Mend it, or take
        it away, wherever you set it.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    FolderNotWhole
}
