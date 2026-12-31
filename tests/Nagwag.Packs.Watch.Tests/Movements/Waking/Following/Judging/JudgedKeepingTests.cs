using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

/// <summary>
/// A photo is kept as it comes in, then the person finder looks at it, and then it goes to the reader. A finder that is
/// broken or slow costs neither.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class JudgedKeepingTests : IPhotoKeeper
{
    private readonly List<(int Found, int Read)> _before = [];
    private JudgeRig _rig = null!;

    /// <inheritdoc />
    Task<LossCause?> IPhotoKeeper.KeepAsync(PhotoEvent during, EyePhoto photo)
    {
        _before.Add((_rig.Finder.Asked.Count, _rig.Follow.Reader.Asks.Count));
        return Task.FromResult<LossCause?>(null);
    }

    /// <inheritdoc />
    void IPhotoKeeper.NoteLost(PhotoEvent during, IReadOnlyList<PhotoLoss> losses)
    {
    }

    /// <inheritdoc />
    void IPhotoKeeper.NoteRead(WatchPhotoRead read)
    {
    }

    /// <summary>A photo asked for by itself is on the disk before the finder or the reader is asked about it.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ASinglePhoto_IsKept_BeforeTheFinderLooks(bool isBroken)
    {
        await using var rig = _rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.Failure = isBroken ? new IOException() : null;
        rig.Follow.Rig.Passed.Keeper = this;

        await rig.Follow.LookAsync();

        Assert.That(_before, Is.EqualTo(new[] { (0, 0) }));
        Assert.That((rig.Finder.Asked.Count, rig.Follow.Reader.Asks.Count), Is.EqualTo((1, 2)),
            "who is there, and all of it");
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

        Assert.That(_before, Is.EqualTo(new[] { (0, 0) }));
    }
}
