using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Lights;
using Nagwag.Devices.Service.Messages.Lights.Holes;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// The infrared lights' tool, offered over MCP: one tool, on or off. The gate has already decided the call by the
/// output it asks; the tool checks it was given that output, and switches the lights through their one turn, so their
/// driver's protection decides the rest.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public sealed class LightsTools
{
    private readonly LightsTurn _turn;

    /// <summary>The lights' tool, switching them only through their one turn.</summary>
    public LightsTools(LightsTurn turn)
    {
        _turn = turn;

        // A switch changes the world outside and destroys nothing, the same output twice leaves the lights as once
        // did, and the light it gives reaches beyond the device.
        var setIllumination = new McpServerToolCreateOptions
        {
            Name = DeviceTool.InfraredSetIllumination.Wire(),
            Title = "infrared.set_illumination",
            ReadOnly = false,
            Destructive = false,
            Idempotent = true,
            OpenWorld = true
        };
        ServerTools =
        [
            McpServerTool.Create(typeof(LightsTools).GetMethod(nameof(SetIlluminationAsync))!, this, setIllumination)
        ];
    }

    /// <summary>The tool, as an MCP server lists and calls it.</summary>
    public IReadOnlyList<McpServerTool> ServerTools { get; }

    /// <summary>
    /// Switches the lights on or off, and throws a call with no action, or with one that isn't the output's, for the
    /// gate to log as the device's own defect. An on is cut off if its state ends before it is done, though lights
    /// already lit stay lit; an off never is.
    /// </summary>
    [Description("""
        Switches the camera's infrared lights on or off. They light the scene for the camera alone, so it can see in
        the dark; people can barely see them, so they warn no one. Off is allowed at any time; on only while the
        camera is verifying an event and the lights are ok. The device checks the request and refuses anything else.
        Answers the output the lights now have.
        """)]
    public async Task<CallToolResult> SetIlluminationAsync(
        [Description("""
            "on" to light them or "off" to darken them, exactly so, in lower case.
            """)]
        LightsOutput output,
        RequestContext<CallToolRequestParams> call,
        CancellationToken cancellationToken)
    {
        // A call no gate let in runs nothing.
        if (!AdmittedCall.TryFindTicket(call, DeviceTool.InfraredSetIllumination, out var ticket, out var notAdmitted))
            return Answer(notAdmitted, isError: true);

        // The output must be the one the gate let the call in for, a check of consistency, never a second decision.
        if (AdmittedCall.ActionOf(call) is not { } admitted)
        {
            var missing = new NoAdmittedActionHoles(output.Wire());
            throw new InvalidOperationException(MessageText.Format(LightsMessage.NoAdmittedAction, missing));
        }

        if (admitted != ToolActions.For(output))
        {
            var mismatch = new NotTheAdmittedActionHoles(output.Wire(), admitted.ToString());
            throw new InvalidOperationException(MessageText.Format(LightsMessage.NotTheAdmittedAction, mismatch));
        }

        // An on is joined to its state's lease, so one still waiting when its state ends is cut off; an off only
        // darkens, so it runs on the caller's token alone, whatever the state does meanwhile.
        if (output == LightsOutput.On)
        {
            using var joined = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, ticket.Lease);
            await _turn.SwitchAsync(LightsRequester.Caller, output, ticket, joined.Token);
        }
        else
        {
            await _turn.SwitchAsync(LightsRequester.Caller, output, ticket, cancellationToken);
        }

        var set = new IlluminationSetHoles(output.Wire());
        return Answer(MessageText.Format(LightsToolMessage.IlluminationSet, set), isError: false);
    }

    /// <summary>The tool's answer in words, marked as an error when the lights were not switched.</summary>
    private static CallToolResult Answer(string text, bool isError) =>
        new()
        {
            Content = [new TextContentBlock { Text = text }],
            IsError = isError
        };
}
