using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Testing.Chat;

namespace Nagwag.Bench.Testing.Evals;

/// <summary>A call the model should put to the person, and the answer he gives to that call and no other.</summary>
public sealed record ExpectedCall(EyeCall Call, ApprovalChoice Answer)
{
    /// <summary>The call written out as the question shows it, which is what two calls are compared by.</summary>
    public string Text => AskedCall.TextOf(Call.Written());
}
