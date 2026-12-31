using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

/// <summary>
/// The person finder looks at a photo first, and then it is kept and goes to the reader. A finder that is broken or
/// slow costs neither.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class JudgedKeepingTests : IPhotoKeeper
{
    private readonly List<(int Found, int Read)> _before = [];
    private JudgeRig _rig = null!;

    /// <inheritdoc />
    void IPhotoKeeper.Keep(PhotoEvent during, EyePhoto photo) =>
        _before.Add((_rig.Finder.Asked.Count, _rig.Follow.Reader.Asks.Count));

    /// <inheritdoc />
    void IPhotoKeeper.NoteRead(WatchPhotoRead read)
    {
    }

    /// <summary>The finder was asked before the photo is kept, and the reader wasn't yet.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task APhoto_IsKeptAfterTheFinder_AndBeforeTheReader(bool isBroken)
    {
        await using var rig = _rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.Failure = isBroken ? new IOException() : null;
        rig.Follow.Rig.Passed.Keeper = this;

        await rig.Follow.LookAsync();

        Assert.That(_before, Is.EqualTo(new[] { (1, 0) }));
        Assert.That(rig.Follow.Reader.Asks, Has.Count.EqualTo(2), "who is there, and all of it");
    }

    /// <summary>A finder that never answers holds a photo for its short wait and no longer.</summary>
    [Test]
    public async Task AHangingFinder_LosesNoPhoto()
    {
        await using var rig = _rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.TakesToLook = TimeSpan.FromMinutes(5);
        rig.Follow.Rig.Passed.Keeper = this;
        var (clock, waits) = (rig.Follow.Rig.Clock, SpotLimits.Default.LookWaits);

        rig.Follow.Rig.MoveAfterSeconds(3);
        await rig.Follow.Rig.UntilAsync(() => clock.Runs(waits) && rig.Finder.Asked.Count == 1, "The wait");
        clock.Advance(waits);
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Reader.Asks.Count == 2, "The look without the finder");

        Assert.That(_before, Is.EqualTo(new[] { (1, 0) }));
    }
}
