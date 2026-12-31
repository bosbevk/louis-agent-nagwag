using Nagwag.Spotter.RfDetr.Tests.Running;

namespace Nagwag.Spotter.RfDetr.Tests.Spotting;

/// <summary>One look runs at a time, and the model is never let go while one is on it.</summary>
public sealed class RfDetrSpotterLettingGoTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly ManualResetEventSlim _goOn = new();
    private TaskCompletionSource _running = null!;
    private SpotterRig _rig = null!;

    [SetUp]
    public void SetUp()
    {
        _goOn.Reset();
        _running = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _rig = new SpotterRig();
        _rig.Calls.OnInfer = HoldTheRun;
    }

    [TearDown]
    public void TearDown()
    {
        _goOn.Set();
        _rig.Dispose();
    }

    /// <summary>A second look waits for the first: the one request and its input are never shared.</summary>
    [Test]
    public async Task TwoLooksAtOnce_NeverShareTheRequest()
    {
        var first = Task.Run(() => _rig.LookAsync());
        await _running.Task.WaitAsync(Patience);

        var second = _rig.LookAsync();

        Assert.That((second.IsCompleted, _rig.Runs), Is.EqualTo((false, 1)));
        _goOn.Set();
        await Task.WhenAll(first, second).WaitAsync(Patience);
        Assert.That(_rig.Runs, Is.EqualTo(12));
    }

    /// <summary>Letting go during a look frees nothing until the look has ended, then frees once.</summary>
    [Test]
    public async Task DisposeDuringALook_FreesNothingUnderIt()
    {
        var look = Task.Run(() => _rig.LookAsync());
        await _running.Task.WaitAsync(Patience);

        var lettingGo = _rig.Spotter.DisposeAsync().AsTask();

        Assert.That(lettingGo.IsCompleted, Is.False);
        Assert.That(Freed(_rig.Calls), Does.Not.Contain("FreeCore"));
        _goOn.Set();
        await Task.WhenAll(look, lettingGo).WaitAsync(Patience);
        await _rig.Spotter.DisposeAsync();
        Assert.That(Freed(_rig.Calls).Count(call => call == "FreeCore"), Is.EqualTo(1));
    }

    /// <summary>
    /// A look that hangs is waited for two seconds and keeps what it uses. When it ends after all, that is freed, once.
    /// </summary>
    [Test]
    public async Task ALookThatHangs_IsLeftWithWhatItUses_UntilItEnds()
    {
        var look = Task.Run(() => _rig.LookAsync());
        await _running.Task.WaitAsync(Patience);

        var lettingGo = _rig.Spotter.DisposeAsync().AsTask();
        _rig.Clock.Advance(TimeSpan.FromSeconds(1.9));
        Assert.That(lettingGo.IsCompleted, Is.False);
        _rig.Clock.Advance(TimeSpan.FromSeconds(0.1));
        await lettingGo.WaitAsync(Patience);

        Assert.That(Freed(_rig.Calls), Does.Not.Contain("FreeCore"));
        _goOn.Set();
        await look.WaitAsync(Patience);
        await _rig.Calls.CoreFreed.WaitAsync(Patience);
        await _rig.Spotter.DisposeAsync();
        Assert.That(Freed(_rig.Calls).Count(call => call == "FreeCore"), Is.EqualTo(1));
    }

    /// <summary>
    /// A model that hangs in its run keeps no other from being loaded and run, or nothing could take its place.
    /// </summary>
    [Test]
    public async Task WhileOneHangs_AnotherLoadsAndLooks()
    {
        var hanging = Task.Run(() => _rig.LookAsync());
        await _running.Task.WaitAsync(Patience);

        var other = Task.Run(async () =>
        {
            using var rig = new SpotterRig();
            return await rig.LookAsync();
        });

        Assert.That(async () => await other.WaitAsync(TimeSpan.FromSeconds(5)), Throws.Nothing);
        Assert.That(hanging.IsCompleted, Is.False);
        _goOn.Set();
        await hanging.WaitAsync(Patience);
    }

    /// <summary>A spotter that was let go looks no more.</summary>
    [Test]
    public async Task ALookAfterLettingGo_IsRefused()
    {
        _goOn.Set();

        await _rig.Spotter.DisposeAsync();

        Assert.That(async () => await _rig.LookAsync(), Throws.TypeOf<ObjectDisposedException>());
        Assert.That(Freed(_rig.Calls), Does.Contain("FreeCore"));
    }

    /// <summary>The calls made so far that free something.</summary>
    private static IEnumerable<string> Freed(FakeOpenVino calls) =>
        calls.Log.Where(call => call.StartsWith("Free", StringComparison.Ordinal)).ToList();

    /// <summary>A run that says it has begun and goes on only when the test lets it.</summary>
    private void HoldTheRun()
    {
        _running.TrySetResult();
        _goOn.Wait(Patience);
    }
}
