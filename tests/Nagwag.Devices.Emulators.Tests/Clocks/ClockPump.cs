using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Devices.Emulators.Tests.Clocks;

/// <summary>
/// Moves a test's clock on while a call is under way, one pass of the driver's loop at a time, and each only once the
/// loop has read its part again. So a test can simply await a call that needs time to go by.
/// </summary>
/// <remarks>
/// A handshake: the loop runs on a thread of its own, so a clock that only ran on would leave a slow loop behind, and
/// the test would turn on how busy the machine is.
/// </remarks>
internal sealed class ClockPump(FakeTimeProvider clock, TimeSpan pass, Func<int> answeredReads, TimeSpan patience)
{
    /// <summary>
    /// Runs this call and ends as it does, giving it at most this much of the test's time. A call that takes longer, or
    /// a loop that stops reading, fails the test by the call's name.
    /// </summary>
    public async Task RunAsync(string name, Func<Task> call, TimeSpan bound)
    {
        var running = call();
        for (var spent = TimeSpan.Zero; !running.IsCompleted && spent < bound; spent += pass)
        {
            await MoveOnePassAsync(name).ConfigureAwait(false);

            // The thread is given back once, so a call this pass ended can say so before the clock moves again. It is
            // never the caller's own thread that carries on, since a test may be blocking that one.
            await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        }

        // Its time is spent, and the clock stands still from here. It may have ended without having said so yet.
        await Task.WhenAny(running, Task.Delay(patience)).ConfigureAwait(false);
        if (!running.IsCompleted)
            throw new AssertionException($"{name} hadn't ended after {bound} on the test's clock.");

        await running.ConfigureAwait(false);
    }

    /// <summary>Moves the clock on by one pass, and waits in real time until the loop has read again.</summary>
    private async Task MoveOnePassAsync(string name)
    {
        int before = answeredReads();
        clock.Advance(pass);

        long since = TimeProvider.System.GetTimestamp();
        while (answeredReads() <= before)
        {
            if (TimeProvider.System.GetElapsedTime(since) > patience)
                throw new AssertionException($"{name}: the loop stopped reading.");
            await Task.Delay(TimeSpan.FromMilliseconds(1)).ConfigureAwait(false);
        }
    }
}
