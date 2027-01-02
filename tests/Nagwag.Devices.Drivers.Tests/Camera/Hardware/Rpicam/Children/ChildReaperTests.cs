using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Children;

/// <summary>
/// The reaper over a child the test plays by hand: whatever goes wrong while a child is ended, it is never lost, only
/// kept until it is seen gone. The adapter's own tests hold the rest, a child reaped in time and one that isn't.
/// </summary>
public sealed class ChildReaperTests
{
    private FakeTimeProvider _clock = null!;
    private ChildReaper _reaper = null!;
    private FakeStillChild _child = null!;

    /// <summary>A reaper on the camera's own limits, and one running child.</summary>
    [SetUp]
    public void MakeTheReaper()
    {
        _clock = new FakeTimeProvider();
        _reaper = new ChildReaper(RpicamLimits.Provisional, _clock);

        var started = new List<FakeStillChild>();
        FakeStillChild.StartingInto(started)([]);
        _child = started.Single();
    }

    /// <summary>Lets the reaper and the child go.</summary>
    [TearDown]
    public void LetThemGo()
    {
        _reaper.Dispose();
        _child.Dispose();
    }

    /// <summary>
    /// A child whose kill or whose wait throws is kept, never thrown about, since nobody saw it go; it is let go once
    /// it has ended.
    /// </summary>
    [Test]
    public void AChildWhoseEndingThrows_IsKept_UntilItIsGone([Values] bool atTheKill)
    {
        var failure = new NotSupportedException();
        _child.ShrugsOffKill = true;
        _child.KillFailure = atTheKill ? failure : null;
        _child.WaitFailure = atTheKill ? null : failure;

        bool? gone = null;
        Assert.That(async () => gone = await _reaper.EndAsync(_child), Throws.Nothing);
        Assert.Multiple(() =>
        {
            Assert.That(gone, Is.False);
            Assert.That(_reaper.HoldsAChild, Is.True);
            Assert.That(_child.IsDisposed, Is.False);
        });

        _child.Exit(FakeStillChild.KilledExit, []);
        Assert.Multiple(() =>
        {
            Assert.That(_reaper.HoldsAChild, Is.False);
            Assert.That(_child.IsDisposed, Is.True);
        });
    }

    /// <summary>A child that couldn't be ended before the reaper was let go is let go at once, never kept.</summary>
    [Test]
    public async Task AChildLeftAfterTheReaperIsLetGo_IsLetGoAtOnce()
    {
        _child.ShrugsOffKill = true;
        var ending = _reaper.EndAsync(_child);
        _reaper.Dispose();

        _clock.Advance(RpicamLimits.Provisional.ReapBound);
        await FakeStillChild.OutcomeOfAsync(ending);

        Assert.Multiple(() =>
        {
            Assert.That(ending.Result, Is.False);
            Assert.That(_child.IsDisposed, Is.True);
            Assert.That(_reaper.HoldsAChild, Is.False);
        });
    }
}
