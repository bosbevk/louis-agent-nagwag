using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Kept;
using static Nagwag.Devices.Service.Tests.Kept.KeptScene;

namespace Nagwag.Devices.Service.Tests.Kept;

/// <summary>
/// Photos that wait for their strip: a drawing that is slow, late, stuck or mixed up costs few photos, never keeps
/// readers from the rest, and leaves the count of the memory right.
/// </summary>
public class KeptStripsTests
{
    private static readonly TimeSpan HalfASecond = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan FifteenSeconds = TimeSpan.FromSeconds(15);

    private KeptScene _scene = null!;

    /// <summary>An empty queue with the real limits.</summary>
    [SetUp]
    public void SetUp() => _scene = new KeptScene();

    /// <summary>The queue goes with its test.</summary>
    [TearDown]
    public void TearDown() => _scene.Dispose();

    /// <summary>
    /// A photo of a movement numbered under one could never be told of, so it is refused before it has a number.
    /// </summary>
    [TestCase(0)]
    [TestCase(-1)]
    public void AMovementUnderOne_IsRefusedAtTheDoor(long movement)
    {
        var shot = _scene.Shot() with { Movement = movement };

        Assert.That(() => _scene.Pictures.Add(shot), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.Multiple(() =>
        {
            Assert.That(_scene.Pictures.TotalBytes, Is.Zero);
            Assert.That(_scene.AddUndrawn(), Is.EqualTo(_scene.NumberAt(1)));
        });
    }

    /// <summary>A strip for a photo that was pushed out leaves the next one as it was, being drawn.</summary>
    [Test]
    public void AStripForAPhotoPushedOut_LeavesTheNextWaiting()
    {
        _scene.AddUndrawn(7 * MiB);
        var (gone, goneFrame) = Take();
        _scene.AddUndrawn(7 * MiB);
        var (next, nextFrame) = Take();

        _scene.Pictures.FinishStrip(gone, WithStrip(goneFrame));
        var before = _scene.Pictures.ReadAfter(null, 4);
        _scene.Pictures.FinishStrip(next, WithStrip(nextFrame));

        Assert.Multiple(() =>
        {
            Assert.That(before.Pictures, Is.Empty);
            Assert.That(before.ReadUpTo, Is.EqualTo(gone));
            Assert.That(PlacesIn(_scene.Pictures.ReadAfter(null, 4)), Is.EqualTo(new[] { 2 }));
        });
    }

    /// <summary>
    /// At most four photos wait for a strip, beside the one being drawn. The one that waited longest goes, and is told
    /// as the strips being behind.
    /// </summary>
    [Test]
    public void MoreThanFourWaiting_LoseTheOldestOfThem()
    {
        _scene.AddUndrawn();
        var (first, frame) = Take();
        for (var count = 0; count < 6; count++) _scene.AddUndrawn();

        _scene.Pictures.FinishStrip(first, WithStrip(frame));
        for (var count = 0; count < 4; count++) _scene.DrawNext();

        var group = _scene.Pictures.ReadAfter(null, 4);
        Assert.Multiple(() =>
        {
            Assert.That(PlacesIn(group), Is.EqualTo(new[] { 1, 4, 5, 6 }));
            Assert.That(GapsIn(group), Is.EqualTo(new[] { (2L, 3L, GapReason.StripsBehind) }));
            Assert.That(_scene.Pictures.LostToStrips, Is.EqualTo(2));
            Assert.That(_scene.Pictures.TotalBytes, Is.EqualTo(500));
        });
    }

    /// <summary>
    /// With strips a little slower than the camera, a reader still gets about as many photos as strips are drawn, each
    /// only a few seconds old.
    /// </summary>
    [Test]
    public void StripsALittleSlowerThanTheCamera_StillReachTheReader()
    {
        KeptNumber? upTo = null;
        var given = 0;
        for (var tick = 1; tick <= 600; tick++)
        {
            // Ten photos for every nine strips, which is what 550 milliseconds a strip comes to.
            _scene.AddUndrawn();
            if (tick % 10 != 0) _scene.DrawNext();

            var group = _scene.Pictures.ReadAfter(upTo, 4);
            Assert.That(group.Pictures.Select(FindAge), Is.All.LessThan(TimeSpan.FromSeconds(4)));
            given += group.Pictures.Count;
            upTo = group.ReadUpTo;
            _scene.Clock.Advance(HalfASecond);
        }

        Assert.That(given, Is.EqualTo(540));
    }

    /// <summary>
    /// A photo whose turn was taken by another drawing isn't lost: it waits again, and is given once it is drawn.
    /// </summary>
    [Test]
    public void APhotoWhoseTurnWasTaken_WaitsAgain()
    {
        _scene.AddUndrawn();
        var (number, frame) = Take();

        _scene.Pictures.FinishStrip(number, TurnTaken(frame));
        var meanwhile = _scene.Pictures.ReadAfter(null, 4);
        _scene.DrawNext();
        var after = _scene.Pictures.ReadAfter(null, 4);

        Assert.Multiple(() =>
        {
            Assert.That((meanwhile.Pictures.Count, meanwhile.Gaps.Count), Is.EqualTo((0, 0)));
            Assert.That(PlacesIn(after), Is.EqualTo(new[] { 1 }));
            Assert.That(after.Gaps, Is.Empty);
        });
    }

    /// <summary>One that comes back to wait counts among the four, so it goes when four newer ones wait.</summary>
    [Test]
    public void APhotoThatWaitsAgain_CountsAmongTheFour()
    {
        _scene.AddUndrawn();
        var (number, frame) = Take();
        for (var count = 0; count < 4; count++) _scene.AddUndrawn();

        _scene.Pictures.FinishStrip(number, TurnTaken(frame));

        Assert.That(GapsIn(_scene.Pictures.ReadAfter(null, 4)),
            Is.EqualTo(new[] { (1L, 1L, GapReason.StripsBehind) }));
    }

    /// <summary>
    /// A photo with no strip fifteen seconds after it came goes by itself, taken for drawing or not, and readers get
    /// the ones after it.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public void WithNoStripInFifteenSeconds_APhotoGoesByItself(bool isTaken)
    {
        _scene.AddDrawn();
        _scene.AddUndrawn();
        if (isTaken) Take();

        _scene.Clock.Advance(FifteenSeconds - TimeSpan.FromTicks(1));
        var justBefore = _scene.Pictures.TotalBytes;
        _scene.Clock.Advance(TimeSpan.FromTicks(1));
        var atFifteen = _scene.Pictures.TotalBytes;
        _scene.AddDrawn();

        var group = _scene.Pictures.ReadAfter(null, 4);
        Assert.Multiple(() =>
        {
            Assert.That((justBefore, atFifteen), Is.EqualTo((200L, 100L)));
            Assert.That(PlacesIn(group), Is.EqualTo(new[] { 1, 3 }));
            Assert.That(GapsIn(group), Is.EqualTo(new[] { (2L, 2L, GapReason.StripFailed) }));
        });
    }

    /// <summary>
    /// A photo that waited again keeps the time it came, so a drawing that is always busy can't hold readers back.
    /// </summary>
    [Test]
    public void WaitingAgain_GivesNoMoreTime()
    {
        _scene.AddUndrawn();
        _scene.Clock.Advance(FifteenSeconds - TimeSpan.FromSeconds(1));
        var (number, frame) = Take();
        _scene.Pictures.FinishStrip(number, TurnTaken(frame));

        _scene.Clock.Advance(TimeSpan.FromSeconds(1));

        Assert.That(_scene.Pictures.TotalBytes, Is.Zero);
    }

    /// <summary>Another photo's strip is never given under this photo's number.</summary>
    [Test]
    public void TheStripOfAnotherPhoto_IsNotGivenAsThisOne()
    {
        _scene.AddUndrawn();
        _scene.Clock.Advance(HalfASecond);
        _scene.AddUndrawn();
        var (first, _) = Take();
        var (second, frame) = Take();

        _scene.Pictures.FinishStrip(first, WithStrip(frame));
        _scene.Pictures.FinishStrip(second, WithStrip(frame));

        var group = _scene.Pictures.ReadAfter(null, 4);
        Assert.Multiple(() =>
        {
            Assert.That(PlacesIn(group), Is.EqualTo(new[] { 2 }));
            Assert.That(GapsIn(group), Is.EqualTo(new[] { (1L, 1L, GapReason.StripFailed) }));
        });
    }

    /// <summary>This photo as it comes back when another drawing had the turn.</summary>
    private static FrameWithStrip TurnTaken(CameraFrame frame) => new(frame, 0, 0) { WasTurnTaken = true };

    /// <summary>How long ago this photo was taken.</summary>
    private TimeSpan FindAge(KeptPicture picture) => _scene.Clock.GetUtcNow() - picture.Facts.TakenAtUtc;

    /// <summary>Takes the photo whose turn it is for drawing.</summary>
    private (KeptNumber Number, CameraFrame Frame) Take() =>
        _scene.Pictures.TryTakeForStrip(out var number, out var frame)
            ? (number, frame)
            : throw new AssertionException("no photo waited for its strip");
}
