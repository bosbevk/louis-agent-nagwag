using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Taking.Packets;

/// <summary>An ordinary look and a burst share the one camera: the look takes a still the burst asked for.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class BurstStillsTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan AMoment = TimeSpan.FromMilliseconds(1);

    private readonly StagedCamera _camera = new();

    /// <summary>
    /// A look never has a still that another look had, that is older than what the visit saw already, that may miss who
    /// moved or that is too old to show how it is now. It waits for the next, and the camera hears nothing of it.
    /// </summary>
    [TestCase("the still the burst follows")]
    [TestCase("another look had it")]
    [TestCase("a look took a later photo itself")]
    [TestCase("asked for before the movement")]
    [TestCase("landed long ago")]
    [TestCase("old as it landed")]
    public async Task AStillThatWontDo_IsLeftForTheNextOne(string why)
    {
        var (pace, stills) = Follow();
        stills.Begin();
        var movedAt = await StageAsync();

        var look = TakeAsync(pace, movedAt);
        var waited = !look.IsCompleted;
        stills.Add(StillOf(10), _camera.Clock.GetUtcNow() + AMoment);
        var had = await look.WaitAsync(Patience);

        Assert.That((waited, had!.CaptureSequence, _camera.Asks), Is.EqualTo((true, 10L, 0)));

        /// <summary>Has the burst hold a still that won't do for this reason, and gives when something moved.</summary>
        async Task<DateTimeOffset?> StageAsync()
        {
            var still = StillOf(5) with { AskedAt = _camera.Clock.GetTimestamp() };
            var askedAt = _camera.Clock.GetUtcNow();
            switch (why)
            {
                case "the still the burst follows":
                    stills.Add(StillOf(4), askedAt);
                    return null;
                case "a look took a later photo itself":
                    pace.NoteTaken(StillOf(9));
                    stills.Add(still, askedAt);
                    return null;
                case "old as it landed":
                    _camera.Clock.Advance(BurstStills.LongestAge + AMoment);
                    stills.Add(still, askedAt);
                    return null;
            }

            stills.Add(still, askedAt);
            if (why == "another look had it") await TakeAsync(pace);
            if (why == "landed long ago") _camera.Clock.Advance(BurstStills.LongestAge + AMoment);
            return why == "asked for before the movement" ? askedAt : null;
        }
    }

    /// <summary>
    /// A burst that ends, or that hasn't begun while the detector judges the first photo, leaves no look waiting: it
    /// asks the camera itself.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ABurstWithNoMoreStills_HasTheLookAskTheCamera(bool began)
    {
        var (pace, stills) = Follow();
        if (began) stills.Begin();
        var look = TakeAsync(pace);
        if (began)
        {
            Assert.That((look.IsCompleted, _camera.Asks), Is.EqualTo((false, 0)), "it waits for a still first");
            stills.Stop(PacketEnd.NoMoney);
        }

        var had = await look.WaitAsync(Patience);

        Assert.That((had is null, _camera.Asks), Is.EqualTo((false, 1)));
    }

    /// <summary>A look that is stopped while it waits ends at once, as one at the camera does.</summary>
    [Test]
    public void AStoppedLook_WaitsForNoStill()
    {
        var (pace, stills) = Follow();
        stills.Begin();
        using var stop = new CancellationTokenSource();
        var look = TakeAsync(pace, stop: stop.Token);

        stop.Cancel();

        Assert.That(async () => await look.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(_camera.Asks, Is.Zero);
    }

    /// <summary>While the burst's camera hangs a look waits no longer than a bound, and asks it by itself.</summary>
    [Test]
    public async Task ABurstWhoseNextStillNeverComes_LeavesTheLookTheCamera()
    {
        var (pace, stills) = Follow();
        stills.Begin();

        var look = TakeAsync(pace);
        var asksBefore = _camera.Asks;
        _camera.Clock.Advance(BurstStills.LongestAge);
        var had = await look.WaitAsync(Patience);

        Assert.That((asksBefore, had is null, _camera.Asks), Is.EqualTo((0, false, 1)));
    }

    /// <summary>What takes the looks' photos, beside a burst that follows still 4.</summary>
    private (PhotoPace Pace, BurstStills Stills) Follow()
    {
        var photographer = new EyePhotographer(_camera.OpenAsync, PhotoLimits.Default, _camera.Clock);
        var limits = WakeLimits.Default;
        var photos = new VisitPhotos(limits.PhotosKept, limits.PhotoBytes, _ => false, _camera.Clock);
        var stills = new BurstStills(StillOf(4), _camera.Clock);
        return (new PhotoPace(photographer, photos, limits, _camera.Clock) { Burst = stills }, stills);
    }

    /// <summary>A look at an Eye that is as it was, for what moved then if anything did.</summary>
    private static Task<EyePhoto?> TakeAsync(PhotoPace pace, DateTimeOffset? movedAt = null,
        CancellationToken stop = default)
    {
        var health = EventPhotosRig.Pretend;
        var hold = new PhotoLock(health, () => Task.FromResult(health), opensByItself: false);
        return pace.TakeForALookAsync(new PhotoAttempt(hold, () => false) { MovedAt = movedAt }, stop);
    }

    /// <summary>The camera's still with this number.</summary>
    private static EyePhoto StillOf(long sequence) => new(StagedCamera.Picture, "") { CaptureSequence = sequence };
}
