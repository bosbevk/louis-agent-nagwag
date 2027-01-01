using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using Nagwag.Packs.Watch.Telling.Sources;
using static Nagwag.Packs.Watch.Noticing.NoticingSensors;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Tests.Noticing.ListeningRig;

namespace Nagwag.Packs.Watch.Tests.Telling.Sources;

/// <summary>What the door receives for each movement, photo and change in what can be heard.</summary>
public sealed class NewsSourceTests
{
    /// <summary>One source for an Eye with these sensors.</summary>
    private static NewsSource ListeningTo(NoticingSensors listened = Both) =>
        new(listened, new FakeTimeProvider(At(0)));

    /// <summary>Each new movement has a walk of its own and names the sensors that noticed it.</summary>
    [Test]
    public void EachMovement_NamesWhoNoticed()
    {
        var source = ListeningTo();
        var first = source.Hear(new Notice.Movement(At(0), MotionSensor)).Single();
        var second = source.Hear(new Notice.Movement(At(10), Radar)).Single();
        var third = source.Hear(new Notice.Movement(At(20), Both)).Single();

        Assert.That((first.Kind, first.When), Is.EqualTo((MotionNoticed, At(0))));
        Assert.That((second.Kind, second.When), Is.EqualTo((RadarNoticed, At(10))));
        Assert.That((third.Kind, third.When), Is.EqualTo((BothNoticed, At(20))));
        Assert.That(first.Movement?.Began, Is.EqualTo(At(0)));
        Assert.That(second.Movement?.Began, Is.EqualTo(At(10)));
        Assert.That(third.Movement?.Began, Is.EqualTo(At(20)));
        Assert.That(new[] { first.Movement, second.Movement, third.Movement }, Is.Unique);
    }

    /// <summary>A movement and its second sensor say on whether they were there from the start.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public void WhatWasThereFromTheStart_SaysSo(bool isFromTheStart)
    {
        var source = ListeningTo();
        var first = source.Hear(new Notice.Movement(At(0), MotionSensor) { IsFromTheStart = isFromTheStart }).Single();
        var second = source.Hear(new Notice.Joined(At(0), Radar) { IsFromTheStart = isFromTheStart }).Single();

        Assert.That((first.IsFromTheStart, second.IsFromTheStart), Is.EqualTo((isFromTheStart, isFromTheStart)));
    }

    /// <summary>The two sensors and the later photo all tell of the same movement.</summary>
    [Test]
    public void AJoinedAndItsPhoto_ShareOneWalk()
    {
        var source = ListeningTo();
        var first = source.Hear(new Notice.Movement(At(0), MotionSensor)).Single();
        var second = source.Hear(new Notice.Joined(At(0), Radar)).Single();
        var photo = source.Hear(new PhotoUse(At(0), PhotoEnd.Opened, 1, At(4)));

        Assert.That((first.Kind, first.When), Is.EqualTo((MotionNoticed, At(0))));
        Assert.That(first.Movement?.Began, Is.EqualTo(At(0)));
        Assert.That((second.Kind, second.When), Is.EqualTo((RadarNoticed, At(0))));
        Assert.That(second.Movement, Is.SameAs(first.Movement));
        Assert.That((photo.Kind, photo.When), Is.EqualTo((PhotoOpened, At(4))));
        Assert.That(photo.Movement, Is.SameAs(first.Movement));
    }

    /// <summary>A photo can still name a forgotten movement by its time, but gets a fresh walk.</summary>
    [Test]
    public void The201stMovement_ForgetsTheFirst()
    {
        var source = ListeningTo();
        var walks = Enumerable.Range(0, 200)
            .Select(second => source.Hear(new Notice.Movement(At(second), Both)).Single().Movement)
            .ToArray();
        Assert.That(source.Hear(new PhotoUse(At(0), PhotoEnd.Opened, 1, At(199))).Movement, Is.SameAs(walks[0]));

        source.Hear(new Notice.Movement(At(200), Both));
        var forgotten = source.Hear(new PhotoUse(At(0), PhotoEnd.Opened, 1, At(201)));
        var remembered = source.Hear(new PhotoUse(At(1), PhotoEnd.Opened, 1, At(202)));
        Assert.That(forgotten.Movement, Is.Not.SameAs(walks[0]));
        Assert.That(forgotten.Movement?.Began, Is.EqualTo(At(0)));
        Assert.That(remembered.Movement, Is.SameAs(walks[1]));
    }

    /// <summary>Only the second cut-off lets the chat say the photo was cut off twice.</summary>
    [Test]
    public void EachPhotoEnd_HasItsKind()
    {
        var source = ListeningTo();
        var once = new Dictionary<PhotoEnd, EyeNews>
        {
            [PhotoEnd.Opened] = PhotoOpened,
            [PhotoEnd.DidntArrive] = PhotoMissing,
            [PhotoEnd.Refused] = PhotoRefused,
            [PhotoEnd.CouldntOpen] = OpenFailed,
            [PhotoEnd.CutOff] = PhotoMissing
        };
        Assert.That(once.Keys, Is.EquivalentTo(Enum.GetValues<PhotoEnd>()));
        foreach (var end in Enum.GetValues<PhotoEnd>())
            CheckPhoto(source, end, 1, once[end]);
        CheckPhoto(source, PhotoEnd.CutOff, 2, CutOffTwice);
    }

    /// <summary>The kind comes from the result, the time from the end and the walk from the beginning.</summary>
    private static void CheckPhoto(NewsSource source, PhotoEnd end, int tries, EyeNews kind)
    {
        var walk = source.Hear(new Notice.Movement(At(0), Both)).Single().Movement;
        var photo = source.Hear(new PhotoUse(At(0), end, tries, At(4)));
        Assert.That(photo, Is.EqualTo(new News(kind, At(4), walk)));
    }

    /// <summary>While the Eye is away, neither sensor acquires a loss of its own.</summary>
    [Test]
    public void TheEyesAbsence_IsOneLossAndOneEnd()
    {
        var source = ListeningTo();
        var away = new Notice.CantHear(At(0), Both) { EyeSilentSince = At(0) };
        Expect(source, away, EyeLost, 0);
        Assert.That(source.Hear(away), Is.Empty);
        Expect(source, new Notice.AnswersAgain(At(10), Both), EyeHeard, 10);
        Assert.That(source.Hear(new Notice.Gap(At(0), At(10), Both)), Is.Empty);
        Assert.That(source.Hear(new Notice.HeardAgain(At(10), Both)), Is.Empty);
    }

    /// <summary>Of the sensors named together only the one whose standing changed is told.</summary>
    [Test]
    public void ASensorsLoss_IsToldOnce()
    {
        var source = ListeningTo();
        Expect(source, new Notice.CantHear(At(0), Radar), RadarLost, 0);
        Expect(source, new Notice.CantHear(At(3), Both), MotionLost, 3);
        Expect(source, new Notice.HeardAgain(At(20), Radar), RadarHeard, 20);
        Expect(source, new Notice.HeardAgain(At(30), Both), MotionHeard, 30);
    }

    /// <summary>Both sensors change together, once each way.</summary>
    [Test]
    public void OneNoticeOfBoth_IsOneNews()
    {
        var source = ListeningTo();
        Expect(source, new Notice.CantHear(At(0), Both), BothLost, 0);
        Expect(source, new Notice.HeardAgain(At(20), Both), BothHeard, 20);
    }

    /// <summary>The Eye answering again says nothing about a radar already lost before it went away.</summary>
    [Test]
    public void ALossFromBefore_OutlivesTheEyesAbsence()
    {
        var source = ListeningTo();
        Expect(source, new Notice.CantHear(At(0), Radar), RadarLost, 0);
        Expect(source, new Notice.CantHear(At(6), Both) { EyeSilentSince = At(6) }, EyeLost, 6);
        Expect(source, new Notice.AnswersAgain(At(20), Both), EyeHeard, 20);
        Assert.That(source.Hear(new Notice.HeardAgain(At(20), MotionSensor)), Is.Empty);
        Assert.That(source.Hear(new Notice.CantHear(At(0), Radar)), Is.Empty);
    }

    /// <summary>Either sensor can be the only one. The Eye still has its own loss and recovery.</summary>
    [Test]
    public void AnEyeWithOneSensor_HasItsOwnKinds()
    {
        foreach (var sensor in new[] { MotionSensor, Radar })
        {
            var source = ListeningTo(sensor);
            var lost = sensor == MotionSensor ? OnlyMotionLost : OnlyRadarLost;
            var heard = sensor == MotionSensor ? OnlyMotionHeard : OnlyRadarHeard;
            Expect(source, new Notice.CantHear(At(0), sensor), lost, 0);
            Expect(source, new Notice.HeardAgain(At(9), sensor), heard, 9);
            Expect(source, new Notice.CantHear(At(10), sensor) { EyeSilentSince = At(11) }, EyeLost, 11);
            Expect(source, new Notice.AnswersAgain(At(20), sensor), EyeHeard, 20);
        }
    }

    /// <summary>A change in hearing gives exactly this news with no walk.</summary>
    private static void Expect(NewsSource source, Notice notice, EyeNews kind, int second) =>
        Assert.That(source.Hear(notice), Is.EqualTo(new[] { new News(kind, At(second)) }));

    /// <summary>The end belongs to the moment listening stopped, however long ago the last notice came.</summary>
    [Test]
    public void TheEnd_HasItsOwnTime()
    {
        var clock = new FakeTimeProvider(At(0));
        var source = new NewsSource(Both, clock);
        source.Hear(new Notice.Movement(At(0), Both));
        clock.Advance(TimeSpan.FromSeconds(7));

        Assert.That(source.HearTheEnd(), Is.EqualTo(new News(ListeningEnded, At(7))));
    }
}
