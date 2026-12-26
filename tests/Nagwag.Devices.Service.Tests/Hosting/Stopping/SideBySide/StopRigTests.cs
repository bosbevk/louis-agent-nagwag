namespace Nagwag.Devices.Service.Tests.Hosting.Stopping.SideBySide;

/// <summary>The stop rig's own waits, which a test that blocks its thread must still be able to use.</summary>
public sealed class StopRigTests
{
    /// <summary>Waiting for a stop to end never needs the thread that asked, so a blocked one hangs nothing.</summary>
    [Test]
    public async Task ItsWaits_NeverGoBackToTheThreadThatAsked()
    {
        var caller = new CountingCaller();
        var stop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var ends = caller.Call(() => StopRig.EndsAsync(stop.Task));
        var noted = caller.Call(() => StopRig.EndedAndNotedAsync(stop.Task));
        stop.SetResult();
        var both = await Task.WhenAll(ends, noted);

        Assert.Multiple(() =>
        {
            Assert.That(both, Is.All.True);
            Assert.That(caller.Posts, Is.Zero);
        });
    }

    /// <summary>A caller's thread that counts how often work is sent back to it.</summary>
    private sealed class CountingCaller : SynchronizationContext
    {
        private int _posts;

        /// <summary>How often work was sent back.</summary>
        public int Posts => Volatile.Read(ref _posts);

        /// <summary>Makes this call on that thread.</summary>
        public Task<T> Call<T>(Func<Task<T>> call)
        {
            var before = Current;
            SetSynchronizationContext(this);
            try
            {
                return call();
            }
            finally
            {
                SetSynchronizationContext(before);
            }
        }

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref _posts);
            base.Post(d, state);
        }
    }
}
