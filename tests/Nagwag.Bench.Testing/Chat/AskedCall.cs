using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Testing.Chat;

/// <summary>
/// A call that waits for a person: the request his answer names, and the call written out with every value whole.
/// </summary>
public sealed record AskedCall(string RequestId, string Call)
{
    /// <summary>The call this request is about.</summary>
    public static AskedCall Of(ToolApprovalRequestContent request)
    {
        var call = (FunctionCallContent)request.ToolCall;
        var values = JsonSerializer.Serialize(call.Arguments);
        return new AskedCall(request.RequestId, $"{call.Name}({values})");
    }
}
