using System.ComponentModel;
using LouisAgent.Abstractions.Messages;

namespace Nagwag.Packs.Watch.Messages.HealthTool.Looking;

/// <summary>What the AI reads of how the looks the program makes by itself went, beside how the Eye is.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum LookingMessage
{
    [Description("The last look that worked had its photo at {At}.")]
    [Holes(typeof(LookedAtHoles))]
    Saw,

    [Description("No look by itself has worked yet in this chat.")]
    SawNothingYet,

    [Description("""
        The newest look failed at {At}: {Reason}.
        Asked what is wrong, say that. Blame no part that isn't named broken here, and no part for being pretend.
        """)]
    [Holes(typeof(LookFailedHoles))]
    Failed,

    [Description("It is trying again by itself.")]
    TriesAgain,

    [Description("It looks again when a sensor notices something.")]
    Waits
}
