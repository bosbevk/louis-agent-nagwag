using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Service.Kept;
using static Nagwag.Devices.Service.Tests.Kept.KeptScene;

namespace Nagwag.Devices.Service.Tests.Kept;

/// <summary>
/// What a reader gets of a watch's photos: all after a number, a few at a time, with every missing one counted and its
/// reason said. Reading takes nothing away.
/// </summary>
public class KeptPicturesTests
{
    private KeptScene _scene = null!;

    /// <summary>An empty queue with the real limits.</summary>
    [SetUp]
    public void SetUp() => _scene = new KeptScene();

    /// <summary>The queue goes with its test.</summary>
    [TearDown]
    public void TearDown() => _scene.Dispose();

    /// <summary>Of three photos that don't fit together the first goes, and the second is told as first held.</summary>
    [Test]
    public void AFullQueue_DropsTheOldest_AndNamesTheFirstStillHeld()
    {
        for (var count = 0; count < 3; count++) _scene.AddDrawn(5 * MiB);

        var group = _scene.Pictures.ReadAfter(null, 4);

        Assert.Multiple(() =>
        {
            Assert.That(PlacesIn(group), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(group.FirstHeld, Is.EqualTo(_scene.NumberAt(2)));
            Assert.That(GapsIn(group), Is.EqualTo(new[] { (1L, 1L, GapReason.QueueFull) }));
            Assert.That(_scene.Pictures.TotalBytes, Is.EqualTo(10L * MiB));
        });
    }

    /// <summary>The limits are the ones that were settled for the Eye's small memory.</summary>
    [Test]
    public void TheLimits_AreTheSettledOnes() =>
        Assert.That(KeptLimits.Default, Is.EqualTo(
            new KeptLimits(12L * MiB, TimeSpan.FromMinutes(10), 4, 100, 4, TimeSpan.FromSeconds(15))));

    /// <summary>Each queue draws its own start's name, so no two ever give the same number.</summary>
    [Test]
    public void EachQueue_HasAStartOfItsOwn()
    {
        using var another = new KeptScene();

        Assert.That(another.AddUndrawn(), Is.Not.EqualTo(_scene.AddUndrawn()));
    }

    /// <summary>A photo comes with its own time, size, heat, movement and light, however late it is read.</summary>
    [Test]
    public void APhoto_ComesWithWhatWasKnownAsItWasTaken()
    {
        var takenAt = _scene.Clock.GetUtcNow();
        var shot = _scene.Shot(500) with
        {
            CameraCelsius = Measurement.NotMeasured,
            Movement = 7,
            IsLightSettled = false
        };
        _scene.Pictures.Add(shot);
        _scene.Clock.Advance(TimeSpan.FromSeconds(3));
        _scene.DrawNext(more: 20);

        var picture = _scene.Pictures.ReadAfter(null, 1).Pictures.SingleOrDefault();

        Assert.That(picture?.Facts, Is.EqualTo(new KeptFacts(
            _scene.NumberAt(1), takenAt, 3000, 520, new MeasurementReply(false, null), 7, isLightSettled: false,
            new StripReply(StripOutcome.PutOn, 60, 1296))));
        Assert.That(picture?.Picture.Frame.Jpeg.Length, Is.EqualTo(520));
    }

    /// <summary>
    /// Each read tells how old the photo is by then, the wait for its strip and its way here counted in. A time of day
    /// that was set meanwhile adds two seconds at most, and never makes it younger than nothing.
    /// </summary>
    [TestCase(-0.2, 1200)]
    [TestCase(-3600, 3000)]
    [TestCase(3600, 1000)]
    public void EachRead_TellsHowOldThePhotoIs(double takenAfterNow, long ageMilliseconds)
    {
        var shot = _scene.Shot();
        var takenAt = shot.Frame.TakenAtUtc + TimeSpan.FromSeconds(takenAfterNow);
        var frame = new CameraFrame(shot.Frame.Jpeg.Span, takenAt, shot.Frame.Reading);
        _scene.Pictures.Add(shot with { Frame = frame });
        _scene.Clock.Advance(TimeSpan.FromSeconds(1));
        _scene.DrawNext();

        var first = _scene.Pictures.ReadAfter(null, 1).Pictures.Single().Facts;
        _scene.Clock.Advance(TimeSpan.FromSeconds(4));
        var later = _scene.Pictures.ReadAfter(null, 1).Pictures.Single().Facts;

        Assert.That((first.AgeMilliseconds, later.AgeMilliseconds),
            Is.EqualTo((ageMilliseconds, ageMilliseconds + 4000)));
    }

    /// <summary>
    /// A read gives no more than was asked, and never more than four, and the next one goes on where it ended.
    /// </summary>
    [Test]
    public void ARead_GivesAFewAtATime_AndTheNextGoesOn()
    {
        for (var count = 0; count < 7; count++) _scene.AddDrawn();

        var two = _scene.Pictures.ReadAfter(null, 2);
        var four = _scene.Pictures.ReadAfter(two.ReadUpTo, 50);
        var last = _scene.Pictures.ReadAfter(four.ReadUpTo, 4);
        var none = _scene.Pictures.ReadAfter(last.ReadUpTo, 4);

        Assert.Multiple(() =>
        {
            Assert.That(PlacesIn(two), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(PlacesIn(four), Is.EqualTo(new[] { 3, 4, 5, 6 }));
            Assert.That(PlacesIn(last), Is.EqualTo(new[] { 7 }));
            Assert.That(PlacesIn(none), Is.Empty);
            Assert.That(none.ReadUpTo, Is.EqualTo(_scene.NumberAt(7)));
            Assert.That(() => _scene.Pictures.ReadAfter(null, 0), Throws.InstanceOf<ArgumentOutOfRangeException>());
        });
    }

    /// <summary>An answer that was lost can be asked for again: the same photos come, and none has gone.</summary>
    [Test]
    public void ARepeatedRead_GivesTheSameAgain()
    {
        for (var count = 0; count < 3; count++) _scene.AddDrawn();

        var first = _scene.Pictures.ReadAfter(_scene.NumberAt(1), 4);
        var again = _scene.Pictures.ReadAfter(_scene.NumberAt(1), 4);

        Assert.Multiple(() =>
        {
            Assert.That(PlacesIn(first), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(again.Pictures, Is.EqualTo(first.Pictures));
            Assert.That(again.ReadUpTo, Is.EqualTo(first.ReadUpTo));
            Assert.That(_scene.Pictures.TotalBytes, Is.EqualTo(300));
        });
    }

    /// <summary>
    /// A photo without its strip isn't given, isn't called missing, and holds back what comes after it, so no reader
    /// ever steps over it.
    /// </summary>
    [Test]
    public void APhotoWhoseStripIsNotDrawn_WaitsAndIsNeverSteppedOver()
    {
        _scene.AddDrawn();
        _scene.AddUndrawn();
        _scene.Pictures.NoteMissing(GapReason.CameraFailed);

        var before = _scene.Pictures.ReadAfter(null, 4);
        _scene.DrawNext();
        var after = _scene.Pictures.ReadAfter(before.ReadUpTo, 4);

        Assert.Multiple(() =>
        {
            Assert.That(PlacesIn(before), Is.EqualTo(new[] { 1 }));
            Assert.That(before.Gaps, Is.Empty);
            Assert.That(before.ReadUpTo, Is.EqualTo(_scene.NumberAt(1)));
            Assert.That(PlacesIn(after), Is.EqualTo(new[] { 2 }));
            Assert.That(GapsIn(after), Is.EqualTo(new[] { (3L, 3L, GapReason.CameraFailed) }));
        });
    }

    /// <summary>
    /// A photo whose strip failed, by the drawing's own word or its worker's, is told as missing, never given, and its
    /// bytes are let go at once.
    /// </summary>
    [Test]
    public void APhotoWhoseStripFailed_IsToldAndNeverGiven()
    {
        _scene.AddUndrawn();
        _scene.AddUndrawn();
        _scene.AddUndrawn();
        Assert.That(_scene.Pictures.TryTakeForStrip(out var first, out var frame), Is.True);
        _scene.Pictures.FinishStrip(first!, new(frame!, 0, 0));
        Assert.That(_scene.Pictures.TryTakeForStrip(out var second, out _), Is.True);
        _scene.Pictures.NoteStripFailed(second!);
        _scene.DrawNext();

        var group = _scene.Pictures.ReadAfter(null, 4);

        Assert.Multiple(() =>
        {
            Assert.That(PlacesIn(group), Is.EqualTo(new[] { 3 }));
            Assert.That(GapsIn(group), Is.EqualTo(new[] { (1L, 2L, GapReason.StripFailed) }));
            Assert.That(_scene.Pictures.TotalBytes, Is.EqualTo(100));
        });
    }

    /// <summary>A photo that was due and never taken has a number, and the reason it was given.</summary>
    [Test]
    public void APhotoNeverTaken_IsAGapWithItsReason()
    {
        _scene.AddDrawn();
        _scene.Pictures.NoteMissing(GapReason.CameraClosed);
        _scene.Pictures.NoteMissing(GapReason.CameraClosed);
        _scene.Pictures.NoteMissing(GapReason.Heat);
        _scene.AddDrawn();

        var group = _scene.Pictures.ReadAfter(null, 4);
        var fromInside = _scene.Pictures.ReadAfter(_scene.NumberAt(2), 4);

        Assert.Multiple(() =>
        {
            Assert.That(PlacesIn(group), Is.EqualTo(new[] { 1, 5 }));
            Assert.That(GapsIn(group), Is.EqualTo(new[]
            {
                (2L, 3L, GapReason.CameraClosed), (4L, 4L, GapReason.Heat)
            }));
            Assert.That(GapsIn(fromInside), Is.EqualTo(new[]
            {
                (3L, 3L, GapReason.CameraClosed), (4L, 4L, GapReason.Heat)
            }));
        });
    }

    /// <summary>
    /// A reader who asks after a number of an earlier start gets this start from its beginning, under its own name, so
    /// a restart is never told as a loss.
    /// </summary>
    [Test]
    public void ANumberOfAnotherStart_GetsThisStartFromItsBeginning()
    {
        _scene.AddDrawn();
        _scene.AddDrawn();
        var ofAnEarlierStart = new KeptNumber(StartName.New(), 2);

        var group = _scene.Pictures.ReadAfter(ofAnEarlierStart, 4);

        Assert.Multiple(() =>
        {
            Assert.That(group.Start, Is.EqualTo(_scene.Start));
            Assert.That(PlacesIn(group), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(group.Gaps, Is.Empty);
        });
    }

    /// <summary>
    /// A number this start hasn't given yet, and a start with no photo, give nothing, and the reader hears where the
    /// Eye really is.
    /// </summary>
    [Test]
    public void ANumberNotGivenYet_GivesNothing()
    {
        var empty = _scene.Pictures.ReadAfter(null, 4);
        _scene.AddDrawn();
        _scene.Pictures.NoteMissing(GapReason.Heat);
        var ahead = _scene.Pictures.ReadAfter(_scene.NumberAt(long.MaxValue), 4);

        Assert.Multiple(() =>
        {
            Assert.That((empty.ReadUpTo, empty.FirstHeld), Is.EqualTo(((KeptNumber?)null, (KeptNumber?)null)));
            Assert.That((ahead.Pictures.Count, ahead.Gaps.Count), Is.EqualTo((0, 0)));
            Assert.That(ahead.ReadUpTo, Is.EqualTo(_scene.NumberAt(2)));
        });
    }

    /// <summary>
    /// When too many separate gaps wait to be told, the oldest are told together without their reasons, and not one
    /// missing photo is lost from the count.
    /// </summary>
    [Test]
    public void TooManyGaps_ForgetTheOldestReasons_NeverTheCount()
    {
        using var scene = new KeptScene(KeptLimits.Default with { MostGaps = 3 });
        for (var count = 0; count < 5; count++)
        {
            scene.Pictures.NoteMissing(GapReason.Heat);
            scene.Pictures.NoteMissing(GapReason.CameraClosed);
        }

        Assert.That(GapsIn(scene.Pictures.ReadAfter(null, 4)), Is.EqualTo(new[]
        {
            (1L, 8L, GapReason.ReasonForgotten), (9L, 9L, GapReason.Heat), (10L, 10L, GapReason.CameraClosed)
        }));
    }

    /// <summary>
    /// Gaps with photos between them can't be told together. Once those photos have gone, no more gaps are kept than
    /// may, and every number is still counted.
    /// </summary>
    [Test]
    public void GapsThatWereApart_AreWithinTheirLimitOnceTheyTouch()
    {
        using var scene = new KeptScene(KeptLimits.Default with { MostGaps = 3 });
        for (var count = 0; count < 10; count++)
        {
            scene.Pictures.NoteMissing(GapReason.Heat);
            scene.AddDrawn();
        }

        scene.Clock.Advance(TimeSpan.FromMinutes(10));

        var gaps = scene.Pictures.ReadAfter(null, 4).Gaps;
        Assert.That((gaps.Count, gaps.Sum(gap => gap.CountMissing())), Is.EqualTo((3, 20L)));
    }
}
