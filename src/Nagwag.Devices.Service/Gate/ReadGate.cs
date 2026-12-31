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
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Gate.Failures;
using Nagwag.Devices.Service.Messages.Reads;
using Nagwag.Devices.Service.Messages.Reads.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Gate;

/// <summary>
/// Stands in front of every resource read, and lets one through only when it has a rule for that resource that the
/// camera's state allows. Anything else is answered as not found and logged, and a read that fails leaves as one
/// fixed failure.
/// </summary>
/// <remarks>
/// A gatekeeper, as the tool gate is: the one place a read's permission is decided. It knows a resource by the name
/// the contract gives it, the one the SDK matched the address to, never by its type, so no resource has to be known
/// here to be refused.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class ReadGate(CameraStates states, CallPermissions permissions, ILogger<ReadGate> logger)
{
    // Each resource by its exact contract name, as the tool gate finds a tool: no other case, and no alias.
    private static readonly FrozenDictionary<string, DeviceResource> ResourcesByName =
        Enum.GetValues<DeviceResource>().ToFrozenDictionary(resource => resource.Wire(), StringComparer.Ordinal);

    /// <summary>The read filter the service's MCP server runs every resources/read through.</summary>
    public McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> Guard(
        McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> next) =>
        async (read, cancellationToken) =>
        {
            var state = states.Current;
            if (!IsLetThrough(read, state))
                throw Refused(read, state);

            try
            {
                var answer = await next(read, cancellationToken);

                // A read may have waited for its turn, and a state that ended meanwhile takes its leave back.
                var stateNow = states.Current;
                return IsLetThrough(read, stateNow) ? answer : throw Refused(read, stateNow);
            }
            // The gate's own refusal and the SDK's answers, such as its not-found, leave as they were thrown.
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
    public bool Allows(DeviceResource resource, OperatingState state) =>
        (resource, state) switch
        {
            // A picture is read wherever its capture was let in; the state since doesn't take its link back.
            (DeviceResource.CameraFrame, _) => true,
            // Anybody can write a watch's address, so its photos are read only where one may be asked for.
            (DeviceResource.CameraWatchPhotos, _) => permissions.Allows(state, DeviceAction.CameraWatch),
            // The health is read in every state, Fault above all, where it says what went wrong.
            (DeviceResource.Health, _) => true,
            // The lights' reading only reports, from memory, so it is read in every state too.
            (DeviceResource.Infrared, _) => true,
            _ => false
        };

    /// <summary>
    /// A read goes on when nothing serves its address, so the SDK answers it, or when its resource's rule allows it in
    /// this state.
    /// </summary>
    private bool IsLetThrough(RequestContext<ReadResourceRequestParams> read, OperatingState state) =>
        read.MatchedPrimitive is null || (TryFindResource(read, out var resource) && Allows(resource, state));

    /// <summary>The resource this read's address was matched to, unless it is one the contract doesn't name.</summary>
    private static bool TryFindResource(RequestContext<ReadResourceRequestParams> read, out DeviceResource resource)
    {
        resource = default;

        // Only a resource can match a read's address; anything else here has no rule.
        return read.MatchedPrimitive is McpServerResource matched
               && ResourcesByName.TryGetValue(matched.ProtocolResourceTemplate.Name, out resource);
    }

    /// <summary>
    /// The SDK's own not-found for a read the gate won't let through in this state, logged with its address.
    /// </summary>
    private McpProtocolException Refused(RequestContext<ReadResourceRequestParams> read, OperatingState state)
    {
        logger.LogWarning("{Warning}", RefusalInWords(read, state));
        return ResourceNotFound.For(read.Params.Uri, read.Server.NegotiatedProtocolVersion);
    }

    /// <summary>Why the gate refused a read: the camera's state, or having no rule for it at all.</summary>
    private static string RefusalInWords(RequestContext<ReadResourceRequestParams> read, OperatingState state)
    {
        var uri = read.Params.Uri;
        if (TryFindResource(read, out var resource) && resource is DeviceResource.CameraWatchPhotos)
        {
            var notInThisState = new ReadStateRefusedHoles(uri, state.Wire());
            return MessageText.Format(ReadMessage.ReadStateRefused, notInThisState);
        }

        var noRule = new NoReadRuleHoles(uri);
        return MessageText.Format(ReadMessage.NoReadRule, noRule);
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
