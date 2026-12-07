using System.Diagnostics.CodeAnalysis;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Speech;
using Nagwag.Devices.Service.Messages.Speech.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Speech;

/// <summary>
/// Whose turn it is to speak, so the speaker says one utterance at a time and rests after each. An utterance takes the
/// turn before it starts and frees it once the speaker is silent.
/// </summary>
/// <remarks>
/// Balking, as the camera's work is: an utterance goes ahead only when the speaker is free and rested, and is refused
/// at once otherwise, never queued. Two utterances at once can't be understood, and one that waited in a queue would
/// be heard after the moment it was meant for. Refused, the caller hears why and how long, and asks again.
/// </remarks>
public sealed class SpeechTurn(SpeechLimits limits, TimeProvider clock, CameraStates states)
{
    private bool _speaking;
    private DateTimeOffset? _restsUntil;

    /// <summary>
    /// Takes the speaker for one utterance with no ticket to check, or says it is speaking or resting, and for how
    /// long.
    /// </summary>
    public bool TryTake([MaybeNullWhen(true)] out string refusal)
    {
        using var held = states.Hold();
        return TryTakeFree(out refusal);
    }

    /// <summary>
    /// Takes the speaker under the ticket the utterance was let in with, and hands back the call's token joined to the
    /// ticket's lease; or says why not, a state that changed since, speaking, or resting and for how long.
    /// </summary>
    public bool TryTake(
        StateTicket ticket,
        CancellationToken callToken,
        [NotNullWhen(true)] out CancellationTokenSource? joined,
        [NotNullWhen(false)] out string? refusal)
    {
        if (!TryTakeUnder(ticket, out refusal))
        {
            joined = null;
            return false;
        }

        // Joined once the gate is let go: a state that ended in between has cancelled its lease, so the utterance
        // then stops as it starts.
        joined = CancellationTokenSource.CreateLinkedTokenSource(callToken, ticket.Lease);
        return true;
    }

    /// <summary>Frees the speaker once it is silent, and starts its rest from now.</summary>
    public void Free()
    {
        using var held = states.Hold();
        _speaking = false;
        _restsUntil = clock.GetUtcNow() + limits.Cooldown;
    }

    /// <summary>
    /// Takes the speaker if the ticket is of the state now and the speaker is free and rested, all asked with the gate
    /// held, so no change of state can come between them.
    /// </summary>
    private bool TryTakeUnder(StateTicket ticket, [NotNullWhen(false)] out string? refusal)
    {
        using var held = states.Hold();
        if (held.IsCurrent(ticket))
            return TryTakeFree(out refusal);

        refusal = MessageText.Template(SpeechToolMessage.StateChanged);
        return false;
    }

    /// <summary>Takes the speaker if it is free and rested; the gate is already held.</summary>
    private bool TryTakeFree([MaybeNullWhen(true)] out string refusal)
    {
        if (_speaking)
        {
            refusal = MessageText.Template(SpeechToolMessage.Speaking);
            return false;
        }

        var now = clock.GetUtcNow();
        if (_restsUntil is { } until && now < until)
        {
            var resting = new CoolingDownHoles(WholeSecondsLeft(until - now));
            refusal = MessageText.Format(SpeechToolMessage.CoolingDown, resting);
            return false;
        }

        _speaking = true;
        refusal = null;
        return true;
    }

    /// <summary>The rest left in whole seconds, rounded up, so half a second left is still one.</summary>
    private static int WholeSecondsLeft(TimeSpan left) => (int)Math.Ceiling(left.TotalSeconds);
}
