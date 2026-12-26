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
        return new AskedCall(request.RequestId, TextOf(call));
    }

    /// <summary>A call written out: the tool's name, then every value it is given.</summary>
    public static string TextOf(FunctionCallContent call) => $"{call.Name}({InputOf(call)})";

    /// <summary>What a call gives its tool, as JSON; an empty object when it gives nothing.</summary>
    public static string InputOf(FunctionCallContent call) =>
        JsonSerializer.Serialize(call.Arguments ?? new Dictionary<string, object?>());
}
