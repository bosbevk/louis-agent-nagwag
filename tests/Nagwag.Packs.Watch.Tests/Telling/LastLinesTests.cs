using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Packs.Watch.Tests.Telling;

/// <summary>What comes before the last line and which photos can still be told afterwards.</summary>
public sealed class LastLinesTests
{
    /// <summary>The photo opened four seconds after the movement began.</summary>
    [Test]
    public void AUsedPhoto_KeepsBothItsTimes()
    {
        var run = new DoorRun();
        var walk = run.Give(0, MotionNoticed);
        run.Give(4, PhotoOpened, walk);

        run.ExpectLines((0, MotionNoticed), (4, PhotoOpened));
        var photo = run.Lines.Last().Line;
        Assert.That(photo.When, Is.EqualTo(DateTimeOffset.UnixEpoch.AddSeconds(4)));
        Assert.That(photo.Movement?.Began, Is.EqualTo(DateTimeOffset.UnixEpoch));
    }

    /// <summary>The listening stops once. A different Eye can still end the chat.</summary>
    [Test]
    public void TheListeningsOwnEnd_IsSaidOnce_AfterWhatWaited()
    {
        var run = TwoWaiting();
        run.Give(6, ListeningEnded);
        run.Give(7, MotionNoticed);
        run.Give(8, ListeningEnded);
        run.Give(9, AnotherEye);

        run.ExpectMessages((6, Subject.Radar, 2, RadarNoticed));
        run.ExpectLines((0, RadarNoticed), (6, ListeningEnded), (9, AnotherEye));
        Assert.That(run.Lines[1].Line.ComesLast, Is.True);

        var quiet = TwoWaiting();
        quiet.Quiet(5);
        quiet.Give(6, ListeningEnded);
        quiet.Give(7, ListeningEnded);
        quiet.ExpectMessages();
        quiet.ExpectLines((0, RadarNoticed), (6, ListeningEnded));
    }

    /// <summary>A different Eye ends the chat after the last count, even for a photo on its way.</summary>
    [Test]
    public void AnotherEye_ComesAfterWhatWaited()
    {
        var run = TwoWaiting();
        run.Give(6, AnotherEye);
        run.Give(7, PhotoOpened);
        run.Give(8, AnotherEye);
        run.Through(610);

        run.ExpectMessages((6, Subject.Radar, 2, RadarNoticed));
        run.ExpectLines((0, RadarNoticed), (6, AnotherEye));
        Assert.That(run.Lines.Last().Line.ComesLast, Is.True);
    }

    /// <summary>Two movements are still in the radar's count.</summary>
    private static DoorRun TwoWaiting()
    {
        var run = new DoorRun();
        run.Give(0, RadarNoticed);
        run.Give(2, RadarNoticed);
        run.Give(4, RadarNoticed);
        return run;
    }

    /// <summary>Both the photo that opened and the one that failed can finish after listening stops.</summary>
    [Test]
    public void APhotoOnItsWay_IsToldAfterTheEnd()
    {
        var run = new DoorRun();
        run.Give(0, ListeningEnded);
        run.Give(1, PhotoOpened);
        run.Give(2, PhotoMissing);

        run.ExpectLines((0, ListeningEnded), (1, PhotoOpened), (2, PhotoMissing));
        run.ExpectMessages();
    }
}
