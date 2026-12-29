using System.ComponentModel;
using LouisAgent.Abstractions.Tools;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Packs.Watch.Health;

/// <summary>
/// The tool that says how the Eye is. It asks the Eye anew each time, so the AI never gets an earlier answer.
/// </summary>
/// <param name="eye">Where the Eye answers, or none when the settings name no Eye.</param>
/// <param name="limits">How long the Eye may take and how much it may answer.</param>
/// <param name="isMissing">Whether the settings say the Eye has no such part.</param>
/// <param name="findWatch">Says whether this program looks by itself, asked anew each time too.</param>
/// <param name="tellLooks">Says how its looks went; none, or left out, where it never looks by itself.</param>
public sealed class HealthTools(Uri? eye, EyeHealthLimits limits, Func<DevicePart, bool> isMissing,
    Func<WatchCondition> findWatch, Func<string?>? tellLooks = null)
{
    // The method's name is the tool's, and the AI knows it by that, so it has no Async at its end.

    /// <summary>Reads how the Eye is.</summary>
    [Description("""
        Reads how the Eye is now: what is broken and why, what isn't seen, what works, what is pretend, its state, its
        photo switch, how warm its own small computer's chip is with the limits the Eye gives, and whether this program
        looks by itself. The chip's number isn't the room's temperature. It says nothing of the house, so never call
        anything but the Eye well or safe.
        """)]
    [ToolEffect(ReadOnly = true, Destructive = false, Idempotent = false, OpenWorld = true)]
    public async Task<string> ReadEyeHealth(CancellationToken cancellationToken)
    {
        // The read takes no stop of its own and ends within the time the limits give it, so whoever stops it is let go
        // at once and the read finishes by itself.
        var read = await EyeHealthReader.ReadAsync(eye, limits).WaitAsync(cancellationToken);
        var health = HealthWords.Tell(read, isMissing, findWatch());
        // Told also when the Eye doesn't answer, since that is when a person asks what is wrong.
        return tellLooks?.Invoke() is { } looks ? string.Join('\n', health, looks) : health;
    }
}
