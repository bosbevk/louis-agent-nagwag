using Microsoft.Extensions.Time.Testing;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Clocks;

/// <summary>A test that moves a clock can tell work that goes on from work that waits for that clock.</summary>
public sealed class WorkUnderWayTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>
    /// It goes on before the wait and after it, however long that takes, and rests while only the clock can end it.
    /// </summary>
    [Test]
    public async Task Work_GoesOnUntilItWaits_AndAgainAfterwards()
    {
        var clock = new FakeTimeProvider();
        var work = new WorkUnderWay();
        using var before = new ManualResetEventSlim();
        using var after = new ManualResetEventSlim();
        var task = work.Start(() => Task.Run(async () =>
        {
            // Each on a thread of its own, as the work on a model's answer is.
            await Task.Run(() => before.Wait(Patience));
            await Task.Delay(TimeSpan.FromSeconds(1), clock);
            await Task.Run(() => after.Wait(Patience));
        }));

        // Longer than any pause a test could take for the end of it.
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        Assert.That(work.IsGoingOn, Is.True);

        before.Set();
        await UntilAtRestAsync(work);
        Assert.That(task.IsCompleted, Is.False);

        clock.Advance(TimeSpan.FromSeconds(1));
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        Assert.That(work.IsGoingOn, Is.True);

        after.Set();
        await task.WaitAsync(Patience);
        await UntilAtRestAsync(work);
    }

    /// <summary>What the test itself does, and starts later, is none of it.</summary>
    [Test]
    public async Task TheTestsOwnWork_DoesNotCount()
    {
        var work = new WorkUnderWay();
        var made = work.Start(() => "made");
        using var end = new ManualResetEventSlim();
        var own = Task.Run(() => end.Wait(Patience));

        await UntilAtRestAsync(work);
        Assert.That((made, own.IsCompleted), Is.EqualTo(("made", false)));

        end.Set();
        await own;
    }

    /// <summary>Waits until it has rested for a while, or fails once the patience is over.</summary>
    private static async Task UntilAtRestAsync(WorkUnderWay work)
    {
        using var over = new CancellationTokenSource(Patience);
        for (var rested = 0; rested < 10; rested = work.IsGoingOn ? 0 : rested + 1)
            await Task.Delay(TimeSpan.FromMilliseconds(5), over.Token).ConfigureAwait(false);
    }
}
