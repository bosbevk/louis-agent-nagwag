using System.ComponentModel;
using LouisAgent.Abstractions.Tools;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Packs.Watch.Warmth;

/// <summary>
/// The tool that says how warm the Eye is. It asks the Eye anew each time, so the AI never gets an earlier number.
/// </summary>
/// <param name="eye">Where the Eye answers, or none when the settings name no Eye.</param>
/// <param name="limits">How long the Eye may take and how much it may answer.</param>
public sealed class WarmthTools(Uri? eye, EyeHealthLimits limits)
{
    // The method's name is the tool's, and the AI knows it by that, so it has no Async at its end.

    /// <summary>Reads how warm the chip in the Eye's small computer is.</summary>
    [Description("""
        Reads how warm the chip in the Eye's small computer is now. That is the chip's own temperature, not the room's
        and not the air's. Nothing judges the number yet, so don't call it normal, high, fine or safe, and don't name a
        limit.
        """)]
    [ToolEffect(ReadOnly = true, Destructive = false, Idempotent = false, OpenWorld = true)]
    public async Task<string> ReadEyeTemperatures(CancellationToken cancellationToken)
    {
        // The read takes no stop of its own and ends within the time the limits give it, so whoever stops it is let go
        // at once and the read finishes by itself.
        var read = await EyeHealthReader.ReadAsync(eye, limits).WaitAsync(cancellationToken);
        return WarmthWords.Tell(read);
    }
}
