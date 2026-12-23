using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Bench.Testing.Evals;

/// <summary>
/// A call that was put to the person, the answer it got, and what the Eye had done in this turn just before that
/// answer.
/// </summary>
/// <param name="Call">The call, written out with its values.</param>
/// <param name="Answer">What he answered.</param>
/// <param name="HeadBefore">The orders the head already had.</param>
/// <param name="PicturesBefore">How many pictures were already taken.</param>
public sealed record AnsweredCall(
    string Call,
    ApprovalChoice Answer,
    IReadOnlyList<AimAngles> HeadBefore,
    int PicturesBefore);
