using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Blocks.Holes;

namespace Nagwag.Bench.Cli.Messages.Awake.Blocks;

/// <summary>The lines of one photo in the chat: what each helper found, that nobody is there, and the answer.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum BlockUserText
{
    [Description("nobody, both agree")] BothSeeNobody,

    [Description("nobody, says the Looking agent")] OnlyTheModelLooked,

    [Description("{Noticed}: {Nobody}")]
    [Holes(typeof(NoticedNobodyHoles))]
    NoticedNobody,

    [Description("├ {Who}{Found}")]
    [Holes(typeof(FoundRowHoles))]
    FoundFirst,

    [Description("└ {Who}{Found}")]
    [Holes(typeof(FoundRowHoles))]
    FoundLast,

    [Description("{Said} Want to see it?")]
    [Holes(typeof(AnswerRowHoles))]
    AnswerWithPhoto
}
