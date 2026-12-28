using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Frames;

namespace Nagwag.Devices.Service.Tests.Frames;

/// <summary>
/// The store keeps the latest twenty pictures, at most 16 MiB in all, each for ten minutes, and drops the oldest
/// first, one with settings of its own before any other. Every store here runs on a pretend clock, so no test waits.
/// </summary>
public class FrameStoreTests
{
    private const int MiB = 1024 * 1024;
    private static readonly TimeSpan TenMinutes = TimeSpan.FromMinutes(10);

    /// <summary>The stamp a picture is kept with, where a test doesn't look at it.</summary>
    private static readonly FrameStamp Stamp = new(OperatingState.Detection, 1, IsAdjusted: false);

    /// <summary>The stamp of a picture that was asked for with settings of its own.</summary>
    private static readonly FrameStamp Adjusted = new(OperatingState.Detection, 1, IsAdjusted: true);

    private FakeTimeProvider _clock = null!;
    private FrameStore _store = null!;

    /// <summary>A store with the real limits, on a clock that moves only when a test moves it.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider();
        _store = new FrameStore(FrameLimits.Default, _clock);
    }

    /// <summary>The store's timer goes with it.</summary>
    [TearDown]
    public void TearDown() => _store.Dispose();

    /// <summary>The store answers for itself as one part of the device, and it is ok.</summary>
    [Test]
    public async Task TheStore_AnswersItsOwnPartOk()
    {
        var health = await _store.CheckHealthAsync(CancellationToken.None);

        Assert.That(health, Is.EqualTo(new[] { PartHealth.Ok(DevicePart.FrameStore) }));
    }

    /// <summary>A picture kept is found, and found again after it was read.</summary>
    [Test]
    public void APictureKept_IsFound_AndFoundAgainAfterItIsRead()
    {
        var picture = Picture(100);

        Assert.That(_store.TryKeep(picture, Stamp, out var id), Is.True);

        Assert.That(_store.TryFind(id, out var first), Is.True);
        Assert.That(_store.TryFind(id, out var second), Is.True);
        Assert.That(first, Is.SameAs(picture));
        Assert.That(second, Is.SameAs(picture));
    }

    /// <summary>
    /// A picture keeps the stamp it was kept with, each its own, and the stamp goes when the picture does: pushed out,
    /// or past its ten minutes.
    /// </summary>
    [Test]
    public void APicture_KeepsItsOwnStamp_UntilItGoes()
    {
        var inAlert = new FrameStamp(OperatingState.Alert, 7, IsAdjusted: true);
        Assert.That(_store.TryKeep(Picture(100), inAlert, out var alertId), Is.True);
        var inDetection = new FrameStamp(OperatingState.Detection, 3, IsAdjusted: false);
        Assert.That(_store.TryKeep(Picture(100), inDetection, out var detectionId), Is.True);

        Assert.That(_store.TryFindStamp(alertId, out var alertStamp), Is.True);
        Assert.That(_store.TryFindStamp(detectionId, out var detectionStamp), Is.True);
        Assert.That(alertStamp, Is.EqualTo(inAlert));
        Assert.That(detectionStamp, Is.EqualTo(inDetection));

        _clock.Advance(TenMinutes);
        Assert.That(_store.TryFindStamp(alertId, out _), Is.False);
    }

    /// <summary>The twenty-first picture pushes out the first, and the second stays.</summary>
    [Test]
    public void TheTwentyFirstPicture_PushesOutTheFirst()
    {
        var ids = Enumerable.Range(0, 21).Select(_ => Keep(Picture(100))).ToList();

        Assert.That(_store.Count, Is.EqualTo(20));
        Assert.That(_store.TryFind(ids[0], out _), Is.False);
        Assert.That(_store.TryFind(ids[1], out _), Is.True);
        Assert.That(_store.TryFind(ids[20], out _), Is.True);
    }

    /// <summary>
    /// A picture that would take the total past 16 MiB pushes out the oldest until it fits: 6, 6 and 3 MiB held,
    /// then 8 MiB more pushes out both 6s.
    /// </summary>
    [Test]
    public void APictureThatWouldPassTheBytes_PushesOutTheOldestUntilItFits()
    {
        var first = Keep(Picture(6 * MiB));
        var second = Keep(Picture(6 * MiB));
        var third = Keep(Picture(3 * MiB));

        var fourth = Keep(Picture(8 * MiB));

        Assert.That(_store.TryFind(first, out _), Is.False);
        Assert.That(_store.TryFind(second, out _), Is.False);
        Assert.That(_store.TryFind(third, out _), Is.True);
        Assert.That(_store.TryFind(fourth, out _), Is.True);
        Assert.That(_store.TotalBytes, Is.EqualTo(11L * MiB));
        Assert.That(_store.TotalBytes, Is.LessThanOrEqualTo(FrameLimits.Default.MaxBytes));
    }

    /// <summary>
    /// However many pictures with settings of their own come after it, an ordinary one stays: the oldest of theirs goes
    /// instead, and an ordinary one that comes later pushes out one of theirs too.
    /// </summary>
    [Test]
    public void AnOrdinaryPicture_IsNeverPushedOut_WhileAnAdjustedOneIsLeft()
    {
        var ordinary = Keep(Picture(100));
        var adjusted = Enumerable.Range(0, 20).Select(_ => Keep(Picture(100), Adjusted)).ToList();
        var later = Keep(Picture(100));

        Assert.That(_store.Count, Is.EqualTo(20));
        Assert.That(_store.TryFind(ordinary, out _), Is.True);
        Assert.That(_store.TryFind(later, out _), Is.True);
        Assert.That(adjusted.Select(id => _store.TryFind(id, out _)),
            Is.EqualTo(Enumerable.Range(0, 20).Select(number => number >= 2)));
    }

    /// <summary>
    /// A picture that needs more room than every adjusted one gives pushes out those first, whatever their age, and
    /// then the oldest ordinary one.
    /// </summary>
    [Test]
    public void OnceNoAdjustedPictureIsLeft_TheOldestOrdinaryOneGoes()
    {
        var first = Keep(Picture(6 * MiB));
        var second = Keep(Picture(3 * MiB));
        var adjusted = Keep(Picture(6 * MiB), Adjusted);

        var large = Keep(Picture(12 * MiB));

        Assert.That(new[] { first, second, adjusted, large }.Select(id => _store.TryFind(id, out _)),
            Is.EqualTo(new[] { false, true, false, true }));
        Assert.That(_store.TotalBytes, Is.EqualTo(15L * MiB));
    }

    /// <summary>A picture larger than 16 MiB on its own is refused, and nothing already held is pushed out.</summary>
    [Test]
    public void APictureLargerThanTheBytesOnItsOwn_IsRefused_AndNothingIsPushedOut()
    {
        var held = Keep(Picture(100));

        Assert.That(_store.TryKeep(Picture(16 * MiB + 1), Stamp, out _), Is.False);

        Assert.That(_store.TryFind(held, out _), Is.True);
        Assert.That(_store.Count, Is.EqualTo(1));
        Assert.That(_store.TotalBytes, Is.EqualTo(100));
    }

    /// <summary>Beside the refusal: a picture of exactly 16 MiB is kept, and pushes out what was there.</summary>
    [Test]
    public void APictureOfExactlyTheBytes_IsKept()
    {
        var held = Keep(Picture(100));

        Assert.That(_store.TryKeep(Picture(16 * MiB), Stamp, out var whole), Is.True);

        Assert.That(_store.TryFind(whole, out _), Is.True);
        Assert.That(_store.TryFind(held, out _), Is.False);
        Assert.That(_store.TotalBytes, Is.EqualTo(16L * MiB));
    }

    /// <summary>One tick before ten minutes a picture is found; at exactly ten minutes it is gone.</summary>
    [Test]
    public void APicture_IsFoundUntilTenMinutes_AndNotAtTenMinutes()
    {
        var id = Keep(Picture(100));

        _clock.Advance(TenMinutes - TimeSpan.FromTicks(1));
        Assert.That(_store.TryFind(id, out _), Is.True);

        _clock.Advance(TimeSpan.FromTicks(1));
        Assert.That(_store.TryFind(id, out _), Is.False);
    }

    /// <summary>
    /// Ten minutes on, with nothing else asked of it, the store's own timer has let every picture go.
    /// </summary>
    [Test]
    public void TenMinutesOn_WithNothingAsked_TheStoreHoldsNothing()
    {
        Keep(Picture(100));
        Keep(Picture(200));
        Keep(Picture(300));

        _clock.Advance(TenMinutes);

        Assert.That(_store.Count, Is.EqualTo(0));
        Assert.That(_store.TotalBytes, Is.EqualTo(0));
    }

    /// <summary>
    /// Two pictures kept a minute apart: ten minutes after the first, only the first is let go, and a minute later
    /// the second.
    /// </summary>
    [Test]
    public void TwoPicturesAMinuteApart_AreLetGoAMinuteApart()
    {
        var first = Keep(Picture(100));
        _clock.Advance(TimeSpan.FromMinutes(1));
        var second = Keep(Picture(200));

        _clock.Advance(TimeSpan.FromMinutes(9));
        Assert.That(_store.Count, Is.EqualTo(1));
        Assert.That(_store.TotalBytes, Is.EqualTo(200));
        Assert.That(_store.TryFind(first, out _), Is.False);
        Assert.That(_store.TryFind(second, out _), Is.True);

        _clock.Advance(TimeSpan.FromMinutes(1));
        Assert.That(_store.Count, Is.EqualTo(0));
    }

    /// <summary>
    /// Fifty pictures kept at once from many tasks leave twenty, each one a keep answered, and the total is what is
    /// held.
    /// </summary>
    [Test]
    public void FiftyPicturesKeptAtOnce_LeaveTwenty_WithTheTotalOfWhatIsHeld()
    {
        var answered = new ConcurrentBag<FrameId>();

        Parallel.For(0, 50, i =>
        {
            Assert.That(_store.TryKeep(Picture(1000 + i), Stamp, out var id), Is.True);
            answered.Add(id);
        });

        var held = answered.Select(id => _store.TryFind(id, out var frame) ? frame : null).OfType<CameraFrame>()
            .ToList();
        Assert.That(answered.Distinct().Count(), Is.EqualTo(50));
        Assert.That(_store.Count, Is.EqualTo(20));
        Assert.That(held, Has.Count.EqualTo(20));
        Assert.That(_store.TotalBytes, Is.EqualTo(held.Sum(frame => (long)frame.Jpeg.Length)));
    }

    /// <summary>A text that is no id, and a well-formed id the store never gave, both find nothing.</summary>
    [Test]
    public void AMalformedIdAndAGuessedId_AreNotFound()
    {
        var kept = Keep(Picture(100));
        var guessed = FrameId.New();

        Assert.That(FrameId.TryParse("not-a-picture", out _), Is.False);
        Assert.That(_store.TryFind(guessed, out _), Is.False);
        Assert.That(_store.TryFind(kept, out _), Is.True);
    }

    /// <summary>Keeps a picture that must be kept, and gives its id.</summary>
    private FrameId Keep(CameraFrame picture, FrameStamp? stamp = null)
    {
        Assert.That(_store.TryKeep(picture, stamp ?? Stamp, out var id), Is.True);
        return id;
    }

    /// <summary>A picture of this many bytes, taken now; the store never looks inside it.</summary>
    private CameraFrame Picture(int bytes) => new(new byte[bytes], _clock.GetUtcNow(), PictureReading.NotSaid);
}
