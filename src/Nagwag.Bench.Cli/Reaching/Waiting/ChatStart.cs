using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Reaching.Waiting;

/// <summary>
/// Has the Eye before the chat starts. Somebody at the keyboard waits for one that isn't on, and stops waiting with
/// Ctrl+C.
/// </summary>
internal static class ChatStart
{
    /// <summary>How the wait came out; none when the person stopped it.</summary>
    /// <param name="line">The program's line to the Eye.</param>
    /// <param name="lineTo">Where that goes, and how long the waits are.</param>
    /// <param name="readHealth">One read of the Eye's health.</param>
    /// <param name="keepsTrying">Whether somebody is there to wait.</param>
    public static async Task<EyeArrival?> WaitForEyeAsync(EyeLine line, EyeLineOptions lineTo,
        Func<Task<HealthRead>> readHealth, bool keepsTrying)
    {
        using var key = new StopKey();
        var wait = new EyeWait(line.OpenAsync, readHealth, lineTo, TimeProvider.System);
        try
        {
            return await wait.ArriveAsync(keepsTrying,
                () => Console.WriteLine(MessageText.Format(BenchUserText.EyeNotOnYet)), key.Pressed);
        }
        catch (OperationCanceledException) when (key.Pressed.IsCancellationRequested)
        {
            return null;
        }
    }
}
