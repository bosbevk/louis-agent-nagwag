using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Warming;

namespace Nagwag.Bench.Checks.Messages.Warming;

/// <summary>What "warming" says to the person who typed it.</summary>
public enum WarmingUserText
{
    [Description("""
        Say for how many minutes, from 1 to 720, and which log of the Eye tells of its movements, or nothing for
        30 minutes and eye-logs/eye.log. It is looked for in the Eye's own account folder. From the repository's root:
          dotnet run --project tests/Nagwag.Bench.Checks -- warming <minutes> <log>
        """)]
    HowTo,

    [Description("This computer can't reach your Eye, so nothing was read. Is it on, and can the chat reach it?")]
    NotReached,

    [Description("""
        Reading how warm your Eye gets, every 10 seconds for {Minutes} minutes. It only reads, and opens no camera.
        Stay with the Eye. Ctrl+C stops the test, and it stops by itself when the camera reaches {Most} C.
        Each line: both temperatures, the processor, the free memory with the camera's own after it, whether the Pi
        slowed itself (0x0 is never), and the movements its sensor counted since the test began.
        """)]
    [Holes(typeof(WarmingStartsHoles))]
    Starts,

    [Description("""
        {At} camera {Camera} C, Pi {Pi} C, busy {Busy}%, free {Free}+{ForCamera} MB, {Throttled}, moved {Movements}
        """)]
    [Holes(typeof(WarmingRowHoles))]
    Row,

    [Description("?")] NotRead,

    [Description("""
        Warmest: camera {Camera} C, Pi {Pi} C. Least free: {Free} MB, and {ForCamera} MB for the camera.
        Movements counted: {Movements}. Rows with a number missing: {Missed} of {Rows}.
        """)]
    [Holes(typeof(WarmingEndsHoles))]
    Ends,

    [Description("""
        The camera got too warm, so the test stopped. This program can't close the camera. The Eye does that by itself
        at this heat, so look whether it did, and pull its plug if not.
        """)]
    TooWarm,

    [Description("""
        A temperature was missing three times in a row, so the test stopped. Is the camera open? Only then it has one.
        """)]
    Blind,

    [Description("You stopped it, so this is no pass and no fail.")] Stopped,

    [Description("The Pi says it slowed itself, or was short of power, since it last started.")] WasThrottled,

    [Description("It never got too warm, but some numbers are missing, so this is no pass and no fail.")] HadGaps,

    [Description("Passed: every number was there, the camera stayed cool and the Pi never slowed itself.")] StayedCool
}
