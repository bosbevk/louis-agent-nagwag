using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Movements.Holding;

/// <summary>The supervised try on a real camera, which ends by itself.</summary>
public sealed class SupervisedTryTests
{
    /// <summary>
    /// A real camera may be asked for ten minutes and no longer, and then the chat ends too, even one that hangs.
    /// </summary>
    [Test]
    public async Task TenMinutes_EndIt()
    {
        var clock = new DeadlineClock(DateTimeOffset.UnixEpoch);
        var supervised = new SupervisedTry(clock);
        var real = EventPhotosRig.HealthWith([]);
        var hold = new PhotoLock(real, () => Task.FromResult(real), onePerEvent: false, supervised);
        using var never = new ManualResetEventSlim();
        var ended = supervised.RunAsync(() =>
        {
            never.Wait();
            return Task.CompletedTask;
        });

        clock.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(1));
        var during = (await hold.LookAsync(CancellationToken.None)).Hold;
        var endedEarly = ended.IsCompleted;
        clock.Advance(TimeSpan.FromSeconds(1));
        var after = (await hold.LookAsync(CancellationToken.None)).Hold;
        await Task.WhenAny(ended, Task.Delay(TimeSpan.FromSeconds(5)));
        var isOver = ended is { IsCompletedSuccessfully: true, Result: true };
        never.Set();

        Assert.That((during, endedEarly, after, isOver),
            Is.EqualTo(((PhotoHold?)null, false, (PhotoHold?)PhotoHold.RealCamera, true)));
    }
}
