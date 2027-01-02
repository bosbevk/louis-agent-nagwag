using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Finding.Holes;

namespace Nagwag.Bench.Cli.Messages.Finding;

/// <summary>What the log keeps of the program that finds people on a photo before a model looks.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum FinderLogMessage
{
    [Description("The person finder {News} (why: {Why}). The watch goes on, with it or without.")]
    [Holes(typeof(FinderNewsHoles))]
    News,

    [Description("hung and is left behind")] Hung,

    [Description("looks at the photos now")] Looks,

    [Description("couldn't be started, and is tried again")] NotStarted,

    [Description("hung too often, and isn't started again for now")] GivenUp,

    [Description("nothing to tell")] NoCause,

    [Description("The person finder's first look, at an empty picture, {End} after {Milliseconds} ms (why: {Why}).")]
    [Holes(typeof(WarmedUpHoles))]
    WarmedUp,

    [Description("went well")] WentWell,

    [Description("didn't come through")] WentWrong,

    [Description("The person finder looks on {Where} (why: {Why}).")]
    [Holes(typeof(CardNewsHoles))]
    Card,

    [Description("the graphics card, with 5 pieces")] OnTheCard,

    [Description("the processor, with 2 pieces")] OnTheProcessor
}
