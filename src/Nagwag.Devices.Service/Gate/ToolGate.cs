using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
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
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Messages.Gate.Holes.Arguments;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Gate;

/// <summary>
/// Stands in front of every tool call: a call whose action the camera's state allows, with every part the action
/// needs ok, goes on to its tool with the ticket of that state and the action; any other is answered as refused,
/// naming why, and no tool runs.
/// </summary>
/// <remarks>
/// A gatekeeper, the one place a call's permission is decided, so no tool asks the state or the register for itself
/// and none can be added that skips them. The state and the ticket are read together, as one ticket, so a change of
/// state can't fall between the check and the ticket the tool carries; a change after it is caught by the tool's
/// take, which refuses a ticket of a state left. Only an action bound to its state's lease is cut off by a change.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class ToolGate(
    CameraStates states,
    CallPermissions permissions,
    HealthRegister register,
    ILogger<ToolGate> logger)
{
    /// <summary>What stands between two parts named in one refusal.</summary>
    private const string PartSeparator = "; ";

    /// <summary>What stands between two reasons in one line of the log.</summary>
    private const string ReasonSeparator = ", ";

    /// <summary>The device's tools by the exact names they are served under, the only names a call may use.</summary>
    private static readonly FrozenDictionary<string, DeviceTool> ToolsByName =
        Enum.GetValues<DeviceTool>().ToFrozenDictionary(tool => tool.Wire(), StringComparer.Ordinal);

    /// <summary>The call filter the service's MCP server runs every tool call through.</summary>
    public McpRequestHandler<CallToolRequestParams, CallToolResult> Guard(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        async (call, cancellationToken) =>
        {
            if (!TryAdmit(call, out var tool, out var ticket, out var refused, out var action))
                return refused;

            try
            {
                return await next(call, cancellationToken);
            }
            // The SDK's own protocol error before the tool began, such as a tool it doesn't know, is the SDK's to
            // answer, as it threw it.
            catch (McpProtocolException) when (!cancellationToken.IsCancellationRequested &&
                                               !AdmittedCall.HasBegun(call))
            {
                throw;
            }
            // Whatever else was thrown stays here: only the gate's own answer leaves, for the caller and the SDK alike.
            catch (Exception failure)
            {
                // The action is the one admitted here, never read back from the call's items, which a filter can clear.
                var begun = AdmittedCall.HasBegun(call);
                return Settle(tool.Value, action.Value, ticket, begun, failure, cancellationToken);
            }
        };

    /// <summary>
    /// Lets the call in under the ticket of the state now, for the action it asks, or answers why not.
    /// </summary>
    private bool TryAdmit(
        RequestContext<CallToolRequestParams> call,
        [NotNullWhen(true)] out DeviceTool? tool,
        [NotNullWhen(true)] out StateTicket? ticket,
        [NotNullWhen(false)] out CallToolResult? refused,
        [NotNullWhen(true)] out DeviceAction? action)
    {
        ticket = null;
        action = null;

        // A name that isn't exactly one of the device's tools is refused here, so no tool is reached without the
        // table, and no other spelling is let in under a tool's permission.
        var name = call.Params.Name;
        if (!ToolsByName.TryGetValue(name, out var known))
        {
            tool = null;
            var notATool = new NotAToolHoles(name);
            refused = RefusedAnswer.Create(MessageText.Format(GateToolMessage.NotATool, notATool), code: null);
            return false;
        }

        tool = known;
        StateTicket now;
        DeviceAction resolved;
        try
        {
            // What the call does is read from its arguments before anything is decided, and a call that can't be read
            // as one action is refused here, so no permission is ever given to a tool's name alone.
            if (!ToolActions.TryResolve(known, call.Params.Arguments, out resolved, out var unreadable))
            {
                refused = RefusedAnswer.Create(unreadable, code: null);
                return false;
            }

            now = states.Ticket;
            refused = RefusalFor(known, resolved, now.State);
        }
        // Deciding is the gate's own work, so a failure in it leaves as the gate's one fixed failure, never the SDK's
        // words or its own, and is kept in the device's log.
        catch (Exception failure)
        {
            var failed = new AdmissionFailedHoles(known.Wire(), DiagnosticText.From(failure));
            logger.LogWarning("{Failed}", MessageText.Format(GateLogMessage.AdmissionFailed, failed));
            throw new ToolFailedException();
        }

        if (refused is not null)
            return false;

        AdmittedCall.Admit(call, now, resolved);
        ticket = now;
        action = resolved;
        return true;
    }

    /// <summary>
    /// Answers a call its tool didn't finish: the caller's own cancellation goes back as theirs, arguments that
    /// couldn't be read are the caller's to check, a change of state is answered "ask again" for an action bound to
    /// its state whose needs are still met, and anything else is logged here and leaves as one fixed failure.
    /// </summary>
    private CallToolResult Settle(
        DeviceTool tool,
        DeviceAction action,
        StateTicket ticket,
        bool begun,
        Exception failure,
        CancellationToken cancellationToken)
    {
        // The caller gave up, whatever else happened: a cancellation of the gate's own, on the caller's token, is the
        // one the SDK knows as the caller's.
        cancellationToken.ThrowIfCancellationRequested();

        // The tool never began, so the SDK couldn't read its arguments; no lease reaches the call before that.
        if (!begun)
        {
            var notRead = new ArgumentsNotReadHoles(tool.Wire(), DiagnosticText.From(failure));
            logger.LogInformation("{NotRead}", MessageText.Format(GateLogMessage.ArgumentsNotRead, notRead));
            var unreadable = new ArgumentsUnreadableHoles(tool.Wire());
            var words = MessageText.Format(GateToolMessage.ArgumentsUnreadable, unreadable);
            return RefusedAnswer.Create(words, code: null);
        }

        // The camera left the state the call was let in under, and the caller still waits for an answer. Only an action
        // bound to that state's lease is cut off by it; a never-stale one, such as the lights' off, failed on its own.
        // A part's fault is in the register before the state it brings can end the lease, so the lease is asked first
        // and the parts after it: with every need still met the state alone cut the call off, and asking again can
        // work; with one unmet the call failed, and the gate would refuse it again.
        var stateEnded = permissions.LeaseBound.Contains(action) && ticket.IsEndedBy(failure);
        IReadOnlyList<PartHealth> down = stateEnded ? FailingPartsOf(action) : [];
        if (stateEnded && down.Count == 0)
        {
            var cutOff = new CallCutOffHoles(tool.Wire(), ticket.State);
            logger.LogInformation("{CutOff}", MessageText.Format(GateLogMessage.CallCutOff, cutOff));
            // Speech never has the code, since part of it was heard already and no program may say it again.
            ToolRefusal? code = tool == DeviceTool.AudioSpeak ? null : ToolRefusal.StateChanged;
            return RefusedAnswer.Create(MessageText.Template(GateToolMessage.StateChangedDuringCall), code);
        }

        logger.LogWarning("{Failed}", FailureInWords(tool, failure, down));
        throw new ToolFailedException();
    }

    /// <summary>
    /// A failure as the device's own log keeps it: by its part's code when a part failed, missed its deadline or went
    /// down as the call was cut off, any other cleaned.
    /// </summary>
    private static string FailureInWords(DeviceTool tool, Exception failure, IReadOnlyList<PartHealth> down)
    {
        var code = failure switch
        {
            PartFailedException partFailed => partFailed.Reason.Wire(),
            DriverTimedOutException => PartReason.DriverTimedOut.Wire(),
            // A bare cancellation names no part, so the parts that went down say why.
            OperationCanceledException when down.Count > 0 => ReasonsInWords(down),
            _ => null
        };
        if (code is not null)
        {
            var part = new ToolPartFailedHoles(tool.Wire(), code);
            return MessageText.Format(GateLogMessage.ToolPartFailed, part);
        }

        var failed = new ToolFailedHoles(tool.Wire(), DiagnosticText.From(failure));
        return MessageText.Format(GateLogMessage.ToolFailed, failed);
    }

    /// <summary>Why these parts are down, each reason's code once.</summary>
    private static string ReasonsInWords(IReadOnlyList<PartHealth> down) =>
        string.Join(ReasonSeparator, down.Select(health => health.Reason!.Value.Wire()).Distinct());

    /// <summary>
    /// Why this call of the tool can't run now: its state doesn't allow the action, or a part the action needs isn't
    /// ok. An action always allowed is never refused.
    /// </summary>
    private CallToolResult? RefusalFor(DeviceTool tool, DeviceAction action, OperatingState state)
    {
        if (permissions.AlwaysAllowed.Contains(action))
            return null;

        if (!permissions.Allows(state, action))
        {
            var notNow = new StateRefusedHoles(tool.Wire(), state);
            var words = MessageText.Format(GateToolMessage.StateRefused, notNow);
            return RefusedAnswer.Create(words, ToolRefusal.StateRefused);
        }

        var failing = FailingPartsOf(action);
        if (failing.Count == 0)
            return null;

        var notOk = new PartsNotOkHoles(tool.Wire(), PartsInWords(failing));
        return RefusedAnswer.Create(MessageText.Format(GateToolMessage.PartsNotOk, notOk), code: null);
    }

    /// <summary>
    /// The parts that leave a need of this action unmet now, each with why; none when every need is met. The register
    /// alone says whether a need is met.
    /// </summary>
    private IReadOnlyList<PartHealth> FailingPartsOf(DeviceAction action) =>
        [.. ActionNeeds.For(action).Select(register.Check).SelectMany(check => check.Failing)];

    /// <summary>
    /// The parts that fail an action's needs, each with how it is and why, as the gate and the controller's lights
    /// both say them.
    /// </summary>
    internal static string PartsInWords(IEnumerable<PartHealth> failing) =>
        string.Join(PartSeparator, failing.Select(PartInWords));

    /// <summary>One part that fails a need, how it is and why, as the register holds it.</summary>
    private static string PartInWords(PartHealth health)
    {
        // The contract gives every part that isn't ok its reason.
        var part = new PartNotOkHoles(health.Part.Wire(), health.Condition.Wire(), health.Reason!.Value.Wire());
        return MessageText.Format(GateToolMessage.PartNotOk, part);
    }
}
