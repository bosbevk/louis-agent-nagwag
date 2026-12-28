using Nagwag.Bench.Cli.Starting.Sections.Reaching;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Reaching.Waiting;

/// <summary>
/// Has the Eye at the chat's start: the line to it and its health. An Eye that isn't on is tried again with a longer
/// wait each time, for as long as somebody is there to wait.
/// </summary>
/// <param name="openLine">One try to have a line to the Eye.</param>
/// <param name="readHealth">One read of its health, as a chat opens with it.</param>
/// <param name="times">The first wait between two tries, and the longest.</param>
/// <param name="clock">The time.</param>
internal sealed class EyeWait(Func<CancellationToken, Task<LineOutcome>> openLine, Func<Task<HealthRead>> readHealth,
    EyeLineOptions times, TimeProvider clock)
{
    /// <summary>Tries until the Eye answers, or what is wrong is nothing that waiting mends.</summary>
    /// <param name="keepsTrying">Whether somebody is there to wait; with nobody, the first try is all.</param>
    /// <param name="sayNotOnYet">Tells them, once, that it will keep trying.</param>
    /// <param name="stop">The person stopping the program, which ends the wait at once.</param>
    public async Task<EyeArrival> ArriveAsync(bool keepsTrying, Action sayNotOnYet, CancellationToken stop)
    {
        var wait = times.RetryAfter;
        var hasOpened = false;
        var hasSaidSo = false;
        while (true)
        {
            var line = await openLine(stop);
            hasOpened |= line is LineOutcome.Opened;
            if (IsBeyondWaiting(line)) return new EyeArrival(line, hasOpened, Opening: null);

            // The read bounds itself and can't be stopped, so a stop doesn't wait for it.
            var read = await readHealth().WaitAsync(stop);
            if (!read.IsSilence || !keepsTrying) return new EyeArrival(line, hasOpened, read);

            if (!hasSaidSo) sayNotOnYet();
            hasSaidSo = true;
            await Task.Delay(wait, clock, stop);
            wait = TimeSpan.FromTicks(Math.Min(wait.Ticks * 2, times.StartRetryAtMost.Ticks));
        }
    }

    /// <summary>Whether no amount of waiting mends this.</summary>
    private static bool IsBeyondWaiting(LineOutcome line) => line is LineOutcome.NoSsh or LineOutcome.KeyRefused
        or LineOutcome.HostKeyUnknown or LineOutcome.PortTaken;
}
