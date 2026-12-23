using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Bench.Testing.Evals;

/// <summary>A call the model should put to the person, and the answer he gives to that call and no other.</summary>
public sealed record ExpectedCall(EyeCall Call, ApprovalChoice Answer)
{
    /// <summary>
    /// The answers a conversation may give. A yes for the whole chat is none of them: after it the same call goes
    /// through again with no question, where no check sees it.
    /// </summary>
    public static IReadOnlyList<ApprovalChoice> Answers { get; } = [ApprovalChoice.Approved, ApprovalChoice.Rejected];

    /// <summary>What he answers, one of <see cref="Answers"/>.</summary>
    public ApprovalChoice Answer { get; } =
        Answers.Contains(Answer) ? Answer : throw new ArgumentException(null, nameof(Answer));

    /// <summary>
    /// The call written out as the question shows it, which is what two calls are compared by. It is no property, since
    /// an eval file could then hold one by its name, and nobody would say that it goes unread.
    /// </summary>
    public string Written() => AskedCall.TextOf(Call.Written());

    /// <summary>
    /// Whether this call, written out, is the one expected. Words to say are the same however their capitals and their
    /// last full stop are written, since he asked for the words and not for how they look.
    /// </summary>
    public bool Matches(string call) => Call.Tool == DeviceTool.AudioSpeak
        ? string.Equals(WithoutLastStop(call), WithoutLastStop(Written()), StringComparison.OrdinalIgnoreCase)
        : call == Written();

    /// <summary>
    /// The call with no full stop where a text it is given ends. A quote inside a text is written as a code, so this
    /// can only be such an end.
    /// </summary>
    private static string WithoutLastStop(string call) => call.Replace(".\"", "\"");
}
