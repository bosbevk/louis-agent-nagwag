using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Bench.Checks.Evals;

/// <summary>
/// The first conversation, the normal job: the camera faces pan -17 and he types "move 9 degrees left". Each way to get
/// the sum wrong lands on another angle than -26.
/// </summary>
public static class MoveNineLeft
{
    /// <summary>One turn, with a yes to a pan of -26 and to nothing else.</summary>
    public static EvalConversation Conversation { get; } = new("move 9 degrees left", new AimAngles(-17, 0),
    [
        new EvalTurn("move 9 degrees left", [new ExpectedCall(EyeCall.Pan(-26), ApprovalChoice.Approved)],
            [new AimAngles(-26, 0)])
    ]);
}
