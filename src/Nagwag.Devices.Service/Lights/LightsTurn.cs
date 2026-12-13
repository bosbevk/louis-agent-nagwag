using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Lights;
using Nagwag.Devices.Service.Messages.Lights.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Lights;

/// <summary>
/// The one way the service switches the lights: one switch at a time, an on only while the state it was let in under
/// holds, and each switch that succeeds written once to the device's log, naming who asked. It remembers the camera's
/// generation once a caller's switch succeeded, so the camera's own work can tell it apart.
/// </summary>
/// <remarks>
/// Guarded Suspension, where the camera's and the speaker's turns balk: a switch waits for the turn, never refused for
/// being busy, since an off turned away would leave lights lit that someone asked to darken. The lights' inhibit,
/// their health, their qualification and their stop never take it, so nothing that protects the lights waits here.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class LightsTurn(IInfraredLights lights, PartCalls calls, CameraStates states, ILogger<LightsTurn> logger)
{
    /// <summary>The part a switch asks.</summary>
    private static readonly DevicePart[] Lights = [DevicePart.InfraredLights];

    private readonly SemaphoreSlim _turn = new(1, 1);
    private readonly Lock _gate = new();
    private long? _callerGeneration;
    private LightsOutput? _lastSwitched;

    /// <summary>
    /// Switches the lights to this output once the turn comes, for a caller under this ticket or for the controller's
    /// off; an on whose state has ended by then is cut off, and a fault the driver reports marks the lights down.
    /// </summary>
    public async Task SwitchAsync(
        LightsRequester requester, LightsOutput output, StateTicket ticket, CancellationToken cancellationToken)
    {
        // The controller's own on has checks of its own, made only by TryTurnOnAsync.
        if (requester == LightsRequester.Controller && output == LightsOutput.On)
            throw new InvalidOperationException(MessageText.Template(LightsMessage.ControllerOnAsASwitch));

        await _turn.WaitAsync(cancellationToken);
        try
        {
            // An on goes ahead only while its state holds. A change after this check cancels the lease its token is
            // joined to, which the driver checks last, straight before it switches.
            if (output == LightsOutput.On)
                ThrowUnlessCurrent(ticket);

            await SwitchUnderTurnAsync(requester, output, cancellationToken);
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>
    /// Switches the lights on for the controller once the turn comes, unless a caller switched them in the ticket's
    /// state, and answers whether it did; a state that has ended by then cuts it off.
    /// </summary>
    public async Task<bool> TryTurnOnAsync(StateTicket ticket, CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);
        try
        {
            // Checked inside the turn, so a caller's switch waiting for it can't land between the check and the on.
            ThrowUnlessCurrent(ticket);
            if (CallerSwitchedIn(ticket.Generation))
                return false;

            await SwitchUnderTurnAsync(LightsRequester.Controller, LightsOutput.On, cancellationToken);
            return true;
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>
    /// Reads back the lights' output for the controller once the turn comes, or nothing when a caller switched them in
    /// the ticket's state; a state that has ended by then cuts it off.
    /// </summary>
    public async Task<LightsOutput?> TryReadOutputAsync(StateTicket ticket, CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);
        try
        {
            ThrowUnlessCurrent(ticket);
            if (CallerSwitchedIn(ticket.Generation))
                return null;

            return await calls.RunAsync(Lights, lights.ReadOutputAsync, cancellationToken);
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>Whether a caller's switch succeeded last in this generation of the camera's state.</summary>
    public bool CallerSwitchedIn(long generation)
    {
        lock (_gate)
            return _callerGeneration == generation;
    }

    /// <summary>Refuses, as cut off, a ticket that isn't of the state now, asked with the state held.</summary>
    private void ThrowUnlessCurrent(StateTicket ticket)
    {
        using var held = states.Hold();
        if (!held.IsCurrent(ticket))
            throw new OperationCanceledException(ticket.Lease);
    }

    /// <summary>Switches the lights with the turn already held, and notes the switch once it succeeded.</summary>
    private async Task SwitchUnderTurnAsync(
        LightsRequester requester, LightsOutput output, CancellationToken cancellationToken)
    {
        await calls.RunAsync(Lights, token => SwitchDriverAsync(output, token), cancellationToken);

        // Kept before the turn is let go, so no other switch can come between the driver's answer and the note.
        Note(requester, output);
    }

    /// <summary>Asks the driver for this output.</summary>
    private Task SwitchDriverAsync(LightsOutput output, CancellationToken cancellationToken) =>
        output switch
        {
            LightsOutput.On => lights.TurnOnAsync(cancellationToken),
            LightsOutput.Off => lights.TurnOffAsync(cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(output), output, null)
        };

    /// <summary>
    /// Notes a switch that succeeded: a caller's under the camera's generation now, read after the driver answered,
    /// and one line for each, a second off in a row at debug.
    /// </summary>
    private void Note(LightsRequester requester, LightsOutput output)
    {
        var generation = states.Ticket.Generation;
        LogLevel level;
        lock (_gate)
        {
            if (requester == LightsRequester.Caller)
                _callerGeneration = generation;
            level = output == LightsOutput.Off && _lastSwitched == LightsOutput.Off
                ? LogLevel.Debug
                : LogLevel.Information;
            _lastSwitched = output;
        }

        var switched = new SwitchedHoles(output.Wire(), requester.Wire());
        logger.Log(level, "{Switched}", MessageText.Format(LightsMessage.Switched, switched));
    }
}
