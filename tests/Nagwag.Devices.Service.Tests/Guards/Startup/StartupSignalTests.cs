using Nagwag.Devices.Service.Guards;

namespace Nagwag.Devices.Service.Tests.Guards.Startup;

/// <summary>
/// The start signal starts closed and only ever opens: a wait for it ends once it opens, or when the waiter gives up.
/// </summary>
public class StartupSignalTests
{
    /// <summary>How long a test waits for a wait that should end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>A new signal is closed, and a wait for it doesn't end on its own.</summary>
    [Test]
    public void ANewSignal_IsClosed_AndAWaitGoesOn()
    {
        var signal = new StartupSignal();

        var waiting = signal.WaitUntilOpenAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(signal.IsOpen, Is.False);
            Assert.That(waiting.IsCompleted, Is.False);
        });
    }

    /// <summary>Opening it ends a wait already under way, and it reads open from then on.</summary>
    [Test]
    public void Opening_EndsAWaitUnderWay()
    {
        var signal = new StartupSignal();
        var waiting = signal.WaitUntilOpenAsync(CancellationToken.None);

        signal.Open();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await waiting.WaitAsync(Patience), Throws.Nothing);
            Assert.That(signal.IsOpen, Is.True);
        });
    }

    /// <summary>Once it is open, a new wait ends at once, and opening it again changes nothing.</summary>
    [Test]
    public void OnceOpen_ANewWaitEndsAtOnce_AndASecondOpenIsHarmless()
    {
        var signal = new StartupSignal();
        signal.Open();

        signal.Open();
        var waiting = signal.WaitUntilOpenAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(signal.IsOpen, Is.True);
            Assert.That(waiting.IsCompletedSuccessfully, Is.True);
        });
    }

    /// <summary>A waiter that gives up stops waiting, and the signal stays closed.</summary>
    [Test]
    public async Task AWaiterThatGivesUp_StopsWaiting()
    {
        var signal = new StartupSignal();
        using var giveUp = new CancellationTokenSource();
        var waiting = signal.WaitUntilOpenAsync(giveUp.Token);

        await giveUp.CancelAsync();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await waiting.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(signal.IsOpen, Is.False);
        });
    }
}
