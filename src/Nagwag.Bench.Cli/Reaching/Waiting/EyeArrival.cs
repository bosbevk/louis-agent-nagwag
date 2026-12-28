using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Reaching.Waiting;

/// <summary>How the wait for the Eye at the chat's start came out.</summary>
/// <param name="Line">How the last try to have a line to it came out.</param>
/// <param name="HasOpenedTheLine">Whether this program opened a line to it on any of its tries.</param>
/// <param name="Opening">
/// The last read of its health; none when the line can't be had however long it waits, so nothing was asked.
/// </param>
internal sealed record EyeArrival(LineOutcome Line, bool HasOpenedTheLine, HealthRead? Opening);
