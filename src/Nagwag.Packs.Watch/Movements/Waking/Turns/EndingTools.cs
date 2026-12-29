using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Abstractions.Tools;
using Nagwag.Packs.Watch.Messages.AwakeTool;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns;

/// <summary>
/// How the AI that was woken ends its turn: with what it came to, as a choice code can read, and its words for the
/// person. The framework asks for it again when a turn ends without it, and nothing written beside it is ever shown.
/// </summary>
/// <param name="turn">The turn that runs.</param>
internal sealed class EndingTools(AwakeTurn turn)
{
    /// <summary>Ends the turn, unless that would keep something from the person.</summary>
    [EndsTurn]
    [Description("""
        Ends your turn. Make it your last call every time you are woken. The person reads the answer in it and nothing
        else you write.
        """)]
    [ToolEffect(ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    public string Conclude(
        [Description("""
            SomethingNew when the person should read your answer. NothingNew when what you saw isn't worth telling, or
            all is as you last told them. CannotTell when you didn't see enough to say.
            """)]
        Finding finding,
        [Description("What the person reads, in one or two short sentences. Leave it empty for NothingNew.")]
        string answer = "",
        [Description("Whether the answer tells the person to get up and look now.")]
        bool getUp = false, CancellationToken cancellationToken = default) =>
        MessageText.Format(turn.TryConclude(finding, answer, getUp, cancellationToken)
            ? AwakeToolMessage.Concluded
            : AwakeToolMessage.NotAnEnd);
}
