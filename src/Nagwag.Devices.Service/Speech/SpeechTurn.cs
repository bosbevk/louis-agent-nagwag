using System.Diagnostics.CodeAnalysis;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Speech;
using Nagwag.Devices.Service.Messages.Speech.Holes;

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
public sealed class SpeechTurn(SpeechLimits limits, TimeProvider clock)
{
    private readonly Lock _gate = new();
    private bool _speaking;
    private DateTimeOffset? _restsUntil;

    /// <summary>Takes the speaker for one utterance, or says it is speaking or resting, and for how long.</summary>
    public bool TryTake([MaybeNullWhen(true)] out string refusal)
    {
        lock (_gate)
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
    }

    /// <summary>Frees the speaker once it is silent, and starts its rest from now.</summary>
    public void Free()
    {
        lock (_gate)
        {
            _speaking = false;
            _restsUntil = clock.GetUtcNow() + limits.Cooldown;
        }
    }

    /// <summary>The rest left in whole seconds, rounded up, so half a second left is still one.</summary>
    private static int WholeSecondsLeft(TimeSpan left) => (int)Math.Ceiling(left.TotalSeconds);
}
