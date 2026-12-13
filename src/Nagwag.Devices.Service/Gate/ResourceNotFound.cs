using LouisAgent.Abstractions.Messages;
using ModelContextProtocol;
using Nagwag.Devices.Service.Messages.Reads;
using Nagwag.Devices.Service.Messages.Reads.Holes;

namespace Nagwag.Devices.Service.Gate;

/// <summary>
/// The SDK's own answer to an address nothing serves: its words, and the code of the protocol version the client
/// agreed. A read the service won't answer gets exactly this, so a reader can't tell it from an address never served.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public static class ResourceNotFound
{
    /// <summary>
    /// The first protocol version whose not-found is the invalid-parameters code; earlier ones have their own.
    /// </summary>
    private const string InvalidParamsSince = "2026-07-28";

    /// <summary>The not-found for this address, in the code of the version the client agreed.</summary>
    public static McpProtocolException For(string uri, string? agreedVersion)
    {
        var missing = new ResourceNotFoundHoles(uri);
        var message = MessageText.Format(ReadToolMessage.ResourceNotFound, missing);
        var code = string.CompareOrdinal(agreedVersion, InvalidParamsSince) >= 0
            ? McpErrorCode.InvalidParams
            : McpErrorCode.ResourceNotFound;
        return new McpProtocolException(message, code);
    }
}
