namespace Nagwag.Devices.Drivers.Tests.Clocks;

/// <summary>
/// A test that moves its clock can wait until everybody due has been woken, on whichever thread that happens.
/// </summary>
public sealed class SteppedClockTests
{
    /// <summary>How long real time is given for something the test has already decided to happen.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The clock is moved past two timers on another thread, which is stuck in the first. Whoever waits hears that not
    /// everybody was woken, and once that thread goes on, that they were, the second timer too.
    /// </summary>
    [Test]
    public async Task WhoeverWaits_HearsWhenTheLastOneDueWasWoken()
    {
        var clock = new SteppedClock();
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var letGo = new ManualResetEventSlim();
        var secondCame = false;
        await using var first = clock.CreateTimer(_ =>
        {
            reached.SetResult();
            letGo.Wait();
        }, null, TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan);
        await using var second = clock.CreateTimer(_ => Volatile.Write(ref secondCame, true), null,
            TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan);

        var moving = Task.Run(() => clock.Advance(TimeSpan.FromSeconds(2)));
        await Task.WhenAny(reached.Task, Task.Delay(Patience));
        bool whileOneIsStuck = clock.SeeEverybodyWoken(TimeSpan.FromMilliseconds(100));
        letGo.Set();
        bool afterwards = clock.SeeEverybodyWoken(Patience);
        bool secondCameByThen = Volatile.Read(ref secondCame);
        await moving;

        Assert.That((whileOneIsStuck, afterwards, secondCameByThen), Is.EqualTo((false, true, true)));
    }
}
