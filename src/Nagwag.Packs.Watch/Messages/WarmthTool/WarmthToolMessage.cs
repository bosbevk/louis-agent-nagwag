using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.WarmthTool.Holes;

namespace Nagwag.Packs.Watch.Messages.WarmthTool;

/// <summary>
/// What the AI reads once it asked how warm the Eye is. All of it is our own words, and a chip with no number is never
/// told as a cool one.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum WarmthToolMessage
{
    [Description("The chip in the Eye's computer: {Celsius} °C, read {Age}.")]
    [Holes(typeof(PiReadHoles))]
    PiRead,

    [Description("""
        The chip in the Eye's computer: no number, since it can't be read.
        That doesn't mean that it is hot, or that it is cool.
        """)]
    PiUnreadable,

    [Description("Nothing judges this yet, so it isn't known whether that is high or low for the Eye.")]
    NotJudged,

    [Description("""
        The Eye didn't answer, or its answer couldn't be read, so how warm it is now isn't known.
        Don't give an earlier number.
        """)]
    NoAnswer,

    [Description("{Seconds} s ago")]
    [Holes(typeof(AgeInSecondsHoles))]
    AgeInSeconds
}
