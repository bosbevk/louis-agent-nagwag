using System.Collections.Frozen;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Gate.Failures;
using Nagwag.Devices.Service.Messages.Reads;
using Nagwag.Devices.Service.Messages.Reads.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Gate;

/// <summary>
/// Stands in front of every resource read. A resource is read only when the gate has a rule for its name that the
/// camera's state allows; an address nothing serves is left to the SDK; any other read is answered as not found, and
/// logged, so an unknown resource is never read by default. A read that fails leaves as one fixed failure.
/// </summary>
/// <remarks>
/// A gatekeeper, as the tool gate is: the one place a read's permission is decided. It knows a resource by the name
/// the contract gives it, the one the SDK matched the address to, never by its type, so no resource has to be known
/// here to be refused.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class ReadGate(CameraStates states, ILogger<ReadGate> logger)
{
    // Each resource by its exact contract name, as the tool gate finds a tool: no other case, and no alias.
    private static readonly FrozenDictionary<string, DeviceResource> ResourcesByName =
        Enum.GetValues<DeviceResource>().ToFrozenDictionary(resource => resource.Wire(), StringComparer.Ordinal);

    /// <summary>The read filter the service's MCP server runs every resources/read through.</summary>
    public McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> Guard(
        McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> next) =>
        async (read, cancellationToken) =>
        {
            if (!IsLetThrough(read))
                throw Refused(read);

            try
            {
                return await next(read, cancellationToken);
            }
            // The SDK's own answers, such as its not-found and the one a resource gives, leave as they were thrown.
            catch (McpException) when (!cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            // Whatever else was thrown stays here: only the gate's own fixed failure leaves, and the log says why.
            catch (Exception failure)
            {
                // The caller gave up, whatever else happened: a cancellation of the gate's own, on the read's token, is
                // the one the SDK knows as the caller's.
                cancellationToken.ThrowIfCancellationRequested();

                logger.LogWarning("{Failed}", FailureInWords(read.Params.Uri, failure));
                throw new ReadFailedException();
            }
        };

    /// <summary>Whether this resource may be read while the camera is in this state.</summary>
    public static bool Allows(DeviceResource resource, OperatingState state) =>
        (resource, state) switch
        {
            // A picture is read wherever its capture was let in; the state since doesn't take its link back.
            (DeviceResource.CameraFrame, _) => true,
            // The health is read in every state, Fault above all, where it says what went wrong.
            (DeviceResource.Health, _) => true,
            // The lights' reading only reports, from memory, so it is read in every state too.
            (DeviceResource.Infrared, _) => true,
            _ => false
        };

    /// <summary>
    /// A read goes on when nothing serves its address, so the SDK answers it, or when its resource's rule allows it.
    /// </summary>
    private bool IsLetThrough(RequestContext<ReadResourceRequestParams> read)
    {
        if (read.MatchedPrimitive is null)
            return true;

        // Only a resource can match a read's address; anything else here has no rule.
        return read.MatchedPrimitive is McpServerResource matched
               && ResourcesByName.TryGetValue(matched.ProtocolResourceTemplate.Name, out var resource)
               && Allows(resource, states.Current);
    }

    /// <summary>The SDK's own not-found for a read the gate won't let through, logged with its address.</summary>
    private McpProtocolException Refused(RequestContext<ReadResourceRequestParams> read)
    {
        var uri = read.Params.Uri;
        var noRule = new NoReadRuleHoles(uri);
        logger.LogWarning("{Warning}", MessageText.Format(ReadMessage.NoReadRule, noRule));
        return ResourceNotFound.For(uri, read.Server.NegotiatedProtocolVersion);
    }

    /// <summary>A read's failure as the device's own log keeps it: a part's by its code, any other cleaned.</summary>
    private static string FailureInWords(string uri, Exception failure)
    {
        if (failure is PartFailedException partFailed)
        {
            var part = new ReadPartFailedHoles(uri, partFailed.Reason.Wire());
            return MessageText.Format(ReadMessage.ReadPartFailed, part);
        }

        var failed = new ReadFailedHoles(uri, DiagnosticText.From(failure));
        return MessageText.Format(ReadMessage.ReadFailed, failed);
    }
}
