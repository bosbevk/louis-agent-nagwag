using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.AskToldTool.Holes;
using Nagwag.Packs.Watch.Messages.EventTool.Holes;

namespace Nagwag.Packs.Watch.Messages.AskToldTool;

/// <summary>What the AI reads once it asked about the picture of something it told.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum AskToldToolMessage
{
    [Description(
        "The kept photo was read again for their question. It was taken at {At} and shows what was there then, not " +
        "what is there now, so say that it is about the photo of {At}. Names such as \"man 1\" stay as you told " +
        "them; this answer gives none.\n{Answered}")]
    [Holes(typeof(ReadAgainHoles))]
    ReadAgain,

    [Description(
        "Nothing was read. The photo of number {Number}, from {At}, isn't kept any more, so tell them that you " +
        "can't look at it again. Don't take a new one in its place. What you told of it stays true of that time.")]
    [Holes(typeof(LetGoHoles))]
    LetGo,

    [Description(
        "Nothing was read. There is no kept photo of anything you told in this chat, so tell them that. Don't take a " +
        "new one in its place.")]
    NothingKept,

    [Description("Nothing was read. Call again with their question about what the picture shows.")]
    NoQuestion,

    [Description("""
        Nothing was read. Several photos are open together, so call again with the event and number of the one they
        mean.
        """)]
    SeveralOpen,

    [Description("""
        Nothing was read. It isn't clear whom they mean, so ask what that person wore. When you know the photo, call
        again with its event and number.
        """)]
    NobodyNamed,

    [Description("""
        Somebody dressed like that is in other events of that day too: {Count}. Say so, and that it may be somebody
        else.
        """)]
    [Holes(typeof(HowManyHoles))]
    OtherEventsToo
}
