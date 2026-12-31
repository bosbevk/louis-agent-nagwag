using Nagwag.Devices.Contract.Camera.Watching;

namespace Nagwag.Devices.Service.Tests.Camera.Watching;

/// <summary>
/// Until when the camera may be held after a look: ten seconds after somebody last asked, or the end of the five
/// minutes without a sign, whichever comes first, and never a moment later.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class WatchLeaseMomentTests
{
    private readonly WatchScene _scene = new();

    /// <summary>Before anybody asked there is no moment to hold it until.</summary>
    [Test]
    public void BeforeAnyWatch_ThereIsNoMoment()
    {
        _scene.Lease.Look(WatchScene.Cool);

        Assert.That(_scene.Lease.HeldUntil, Is.Null);
    }

    /// <summary>The ten seconds count from when somebody asked, and not from the look three seconds later.</summary>
    [Test]
    public void ItCountsFromTheAsking_NotFromTheLook()
    {
        _scene.Notice();
        _scene.Lease.Renew();
        _scene.Clock.Advance(TimeSpan.FromSeconds(3));

        _scene.Lease.Look(WatchScene.Cool);

        Assert.That(FindTimeLeft(), Is.EqualTo(TimeSpan.FromSeconds(7)));
    }

    /// <summary>
    /// The loop was frozen past the ten seconds and somebody asked again before it looked. The moment of the look
    /// before stays as it was, so nothing gives the camera that was open then more time.
    /// </summary>
    [Test]
    public void AskedAgainAfterItRanOut_TheOldMomentIsNotMoved()
    {
        _scene.Notice();
        _scene.Ask(WatchScene.Cool);

        _scene.Clock.Advance(TimeSpan.FromSeconds(12));
        _scene.Lease.Renew();

        Assert.That(FindTimeLeft(), Is.EqualTo(TimeSpan.FromSeconds(-2)));
    }

    /// <summary>Near the end of the five minutes without a sign, that end is the moment.</summary>
    [Test]
    public void NearTheEndOfItsFiveMinutes_ThatIsTheMoment()
    {
        _scene.NoticeByBoth();
        _scene.AskFor(TimeSpan.FromSeconds(296));

        Assert.That(FindTimeLeft(), Is.EqualTo(TimeSpan.FromSeconds(4)));
    }

    /// <summary>Whatever ends the watch leaves no moment to hold the camera until.</summary>
    [Test]
    public void OnceItMayNotBeOpen_ThereIsNoMoment()
    {
        _scene.Notice();
        _scene.Ask(WatchScene.Cool);

        var said = _scene.Ask(WatchScene.Hot);

        Assert.That(said.State, Is.EqualTo(WatchState.Stopped));
        Assert.That(_scene.Lease.HeldUntil, Is.Null);
    }

    /// <summary>A slowed camera isn't held open, so there is no moment either.</summary>
    [Test]
    public void OnASlowedCamera_ThereIsNoMoment()
    {
        _scene.Notice();

        var said = _scene.Ask(WatchScene.Warm);

        Assert.That(said.State, Is.EqualTo(WatchState.Slowed));
        Assert.That(_scene.Lease.HeldUntil, Is.Null);
    }

    /// <summary>How long it is until the moment the last look gave.</summary>
    private TimeSpan? FindTimeLeft() => _scene.Lease.HeldUntil?.FindTimeLeft(_scene.Clock);
}
