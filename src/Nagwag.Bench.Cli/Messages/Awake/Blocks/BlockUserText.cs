using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Blocks.Holes;

namespace Nagwag.Bench.Cli.Messages.Awake.Blocks;

/// <summary>The lines of one photo in the chat: its head, what each helper found, and the answer.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum BlockUserText
{
    [Description("{At}  Photo {Number}")]
    [Holes(typeof(PhotoHeadHoles))]
    Head,

    [Description("{At}  Photo {Number}: nobody, both agree")]
    [Holes(typeof(PhotoHeadHoles))]
    BothSeeNobody,

    [Description("{At}  Photo {Number}: nobody, says the Looking agent")]
    [Holes(typeof(PhotoHeadHoles))]
    OnlyTheModelLooked,

    [Description("├ {Who}{Found}")]
    [Holes(typeof(FoundRowHoles))]
    FoundFirst,

    [Description("└ {Who}{Found}")]
    [Holes(typeof(FoundRowHoles))]
    FoundLast,

    [Description("{Who}: {Said}")]
    [Holes(typeof(AnswerRowHoles))]
    Answer,

    [Description("{Who}: {Said} Want to see it?")]
    [Holes(typeof(AnswerRowHoles))]
    AnswerWithPhoto
}
