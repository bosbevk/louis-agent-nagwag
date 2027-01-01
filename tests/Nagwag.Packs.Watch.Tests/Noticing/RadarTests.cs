using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Tests.Noticing;

/// <summary>What the radar adds to the motion sensor: whose name a notice has, and what is one movement.</summary>
[TestFixture]
public sealed class RadarTests
{
    /// <summary>What a radar tells that says yes in its very first reading.</summary>
    private static readonly Notice.Movement AtTheStart = new(ListeningRig.At(0), NoticingSensors.Radar)
    {
        IsFromTheStart = true
    };

    /// <summary>A movement only the radar notices has the radar's name.</summary>
    [Test]
    public async Task TheRadarAlone_IsNamed()
    {
        await using var rig = new ListeningRig(now => now is 1 ? Reply.RadarYes : Reply.No);

        rig.Pass(4);

        Assert.That(rig.Told, Is.EqualTo(new[] { new Notice.Movement(ListeningRig.At(1), NoticingSensors.Radar) }));
    }

    /// <summary>The radar says no now and then to what is still there, so its yes soon after is no news.</summary>
    [Test]
    public async Task ARadarWithGapsOf5Seconds_IsOneMovement()
    {
        await using var rig = new ListeningRig(now => now % 5 is 0 ? Reply.RadarYes : Reply.No);

        rig.Pass(60);

        Assert.That(rig.Told, Is.EqualTo(new[] { AtTheStart }));
    }

    /// <summary>Ten seconds after its last yes the radar's next one is a movement of its own, and not before.</summary>
    [TestCase(9.9, false)]
    [TestCase(10, true)]
    public async Task ARadarsYes_IsNew_OnceItsLastIsTenSecondsOld(double comes, bool isNew)
    {
        // The ask at 9 is answered late, when the first time is tried.
        await using var rig = new ListeningRig(now => now switch
        {
            0 => Reply.RadarYes,
            9 when !isNew => Reply.RadarYes.Late(comes - 9),
            10 => Reply.RadarYes,
            _ => Reply.No
        });

        rig.Pass(12);

        var later = new Notice.Movement(ListeningRig.At(comes), NoticingSensors.Radar);
        Notice[] told = isNew ? [AtTheStart, later] : [AtTheStart];
        Assert.That(rig.Told, Is.EqualTo(told));
    }

    /// <summary>
    /// Somebody at a desk in front of the radar keeps it at yes, and whoever walks past the motion sensor is still
    /// noticed, each time.
    /// </summary>
    [Test]
    public async Task ARadarThatKeepsItsYes_HidesNoWalkPast()
    {
        await using var rig = new ListeningRig(now => now is 10 or 20 or 30 or 40 ? Reply.BothYes : Reply.RadarYes);

        rig.Pass(60);

        Notice[] all =
        [
            AtTheStart,
            new Notice.Movement(ListeningRig.At(10), NoticingSensors.MotionSensor),
            new Notice.Movement(ListeningRig.At(20), NoticingSensors.MotionSensor),
            new Notice.Movement(ListeningRig.At(30), NoticingSensors.MotionSensor),
            new Notice.Movement(ListeningRig.At(40), NoticingSensors.MotionSensor)
        ];
        Assert.That(rig.Told, Is.EqualTo(all));
    }

    /// <summary>Both sensors in one answer notice the same movement.</summary>
    [Test]
    public async Task BothInOneAnswer_AreOneMovement_NamingBoth()
    {
        await using var rig = new ListeningRig(now => now is 1 ? Reply.BothYes : Reply.No);

        rig.Pass(4);

        Assert.That(rig.Told, Is.EqualTo(new[] { new Notice.Movement(ListeningRig.At(1), ListeningRig.Both) }));
    }

    /// <summary>
    /// Up to three seconds after a movement began, the other sensor's yes belongs to it and has its time. A tenth of a
    /// second later it is a movement of its own.
    /// </summary>
    [TestCase(true, 3, true)]
    [TestCase(true, 3.1, false)]
    [TestCase(false, 3, true)]
    [TestCase(false, 3.1, false)]
    public async Task TheSecondSensor_At3Seconds_Joins_At3Point1_IsItsOwn(bool radarFirst, double after, bool joins)
    {
        var (first, second) = radarFirst ? (Reply.RadarYes, Reply.Yes) : (Reply.Yes, Reply.RadarYes);
        await using var rig = new ListeningRig(now => now switch
        {
            1 => first,
            4 => second.Late(after - 3),
            _ => Reply.No
        });

        rig.Pass(8);

        var (firstBy, secondBy) = radarFirst
            ? (NoticingSensors.Radar, NoticingSensors.MotionSensor)
            : (NoticingSensors.MotionSensor, NoticingSensors.Radar);
        Notice comesLater = joins
            ? new Notice.Joined(ListeningRig.At(1), secondBy)
            : new Notice.Movement(ListeningRig.At(1 + after), secondBy);
        Notice[] told = [new Notice.Movement(ListeningRig.At(1), firstBy), comesLater];
        Assert.That(rig.Told, Is.EqualTo(told));
    }

    /// <summary>
    /// Only the other sensor joins. The same one once more is a movement of its own, also when the other one notices it
    /// in that same answer.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task TheSameSensorOnceMore_Within3Seconds_IsItsOwn(bool withTheRadar)
    {
        await using var rig = new ListeningRig(now => now switch
        {
            1 => Reply.Yes,
            3 => withTheRadar ? Reply.BothYes : Reply.Yes,
            _ => Reply.No
        });

        rig.Pass(6);

        Notice[] two =
        [
            new Notice.Movement(ListeningRig.At(1), NoticingSensors.MotionSensor),
            new Notice.Movement(ListeningRig.At(3), withTheRadar ? ListeningRig.Both : NoticingSensors.MotionSensor)
        ];
        Assert.That(rig.Told, Is.EqualTo(two));
    }

    /// <summary>
    /// One sensor that gives no reading is told by its name, also when its five seconds end between two asks. The other
    /// goes on noticing.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AnEmptyRadarHalf_IsCantHearTheRadarOnly(bool radarIsEmpty)
    {
        await using var rig = new ListeningRig(now => (radarIsEmpty, now) switch
        {
            (_, 0) => Reply.No.Late(0.5),
            (true, _) => Reply.Read(motionSensor: now is 8, radar: null),
            _ => Reply.Read(motionSensor: null, radar: now is 8)
        });
        var (lost, heard) = radarIsEmpty
            ? (NoticingSensors.Radar, NoticingSensors.MotionSensor)
            : (NoticingSensors.MotionSensor, NoticingSensors.Radar);
        var cantHear = new Notice.CantHear(ListeningRig.At(0.5), lost);

        rig.Pass(5.4);
        Assert.That(rig.Told, Is.Empty);

        rig.Pass(0.1);
        Assert.That(rig.Told, Is.EqualTo(new[] { cantHear }));

        rig.Pass(6);
        Notice[] told = [cantHear, new Notice.Movement(ListeningRig.At(8), heard)];
        Assert.That(rig.Told, Is.EqualTo(told));
    }

    /// <summary>
    /// A sensor the Eye has is watched from the start, so one that never was heard is told as lost after the usual
    /// silence, and not a moment sooner. When neither was, that is one notice naming both.
    /// </summary>
    [Test]
    public async Task ASensorOnTheList_IsWatchedFromTheStart()
    {
        await using var noRadar = new ListeningRig(_ => Reply.Read(motionSensor: false, radar: null));
        await using var noMotionSensor = new ListeningRig(_ => Reply.Read(motionSensor: null, radar: false));
        await using var neither = new ListeningRig(_ => Reply.Nothing);

        noRadar.Pass(4.9);
        noMotionSensor.Pass(4.9);
        neither.Pass(4.9);
        Assert.That(noRadar.Told, Is.Empty);
        Assert.That(noMotionSensor.Told, Is.Empty);
        Assert.That(neither.Told, Is.Empty);

        noRadar.Pass(60);
        noMotionSensor.Pass(60);
        neither.Pass(60);
        Assert.Multiple(() =>
        {
            Assert.That(noRadar.Told, Is.EqualTo(new[] { CantHear(NoticingSensors.Radar) }));
            Assert.That(noMotionSensor.Told, Is.EqualTo(new[] { CantHear(NoticingSensors.MotionSensor) }));
            var away = CantHear(ListeningRig.Both) with { EyeSilentSince = ListeningRig.At(0) };
            Assert.That(neither.Told, Is.EqualTo(new[] { away }));
        });

        static Notice.CantHear CantHear(NoticingSensors sensors) => new(ListeningRig.At(0), sensors);
    }

    /// <summary>
    /// A sensor the Eye hasn't got gives no movement and is never told as lost, whatever the Eye answers about it, so
    /// with one sensor there is never a movement of both.
    /// </summary>
    [Test]
    public async Task ASensorThatIsNo_IsNotListenedTo(
        [Values(NoticingSensors.MotionSensor, NoticingSensors.Radar)] NoticingSensors listened,
        [Values] bool answersAllTheSame)
    {
        await using var rig = new ListeningRig(now =>
        {
            bool? other = answersAllTheSame ? now is 8 : null;
            var motion = listened == NoticingSensors.MotionSensor ? now is 8 : other;
            var radar = listened == NoticingSensors.Radar ? now is 8 : other;
            return Reply.Read(motion, radar);
        }, listened);

        rig.Pass(60);

        Assert.That(rig.Told, Is.EqualTo(new[] { new Notice.Movement(ListeningRig.At(8), listened) }));
    }

    /// <summary>
    /// A sensor first read late was told as lost meanwhile, and the stretch before it is a gap since the start.
    /// </summary>
    [Test]
    public async Task ASensorFirstHeardLate_HasAGapSinceTheStart()
    {
        await using var rig = new ListeningRig(now => Reply.Read(motionSensor: false, radar: now < 30 ? null : false));

        rig.Pass(40);

        Notice[] told =
        [
            new Notice.CantHear(ListeningRig.At(0), NoticingSensors.Radar),
            new Notice.Gap(ListeningRig.At(0), ListeningRig.At(30), NoticingSensors.Radar),
            new Notice.HeardAgain(ListeningRig.At(30), NoticingSensors.Radar)
        ];
        Assert.That(rig.Told, Is.EqualTo(told));
    }

    /// <summary>What happens to both sensors at one moment is told once, with both names.</summary>
    [Test]
    public async Task BothLost_IsOneNotice_NamingBoth()
    {
        await using var rig = new ListeningRig(now => now is > 1 and < 10 ? Reply.Nothing : Reply.No);

        rig.Pass(15);

        Notice[] told =
        [
            new Notice.CantHear(ListeningRig.At(1), ListeningRig.Both) { EyeSilentSince = ListeningRig.At(1) },
            new Notice.AnswersAgain(ListeningRig.At(10), ListeningRig.Both),
            new Notice.Gap(ListeningRig.At(1), ListeningRig.At(10), ListeningRig.Both),
            new Notice.HeardAgain(ListeningRig.At(10), ListeningRig.Both)
        ];
        Assert.That(rig.Told, Is.EqualTo(told));
    }

    /// <summary>
    /// Two sensors lost apart have a notice each. A refusal starts both waits together, so one notice names
    /// both sensors and gives the later reading.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task LostTwoSecondsApart_EachHasItsOwnLastReading(bool thenRefused)
    {
        await using var rig = new ListeningRig(now => now switch
        {
            <= 1 => Reply.No,
            <= 3 => Reply.Read(motionSensor: false, radar: null),
            4 when thenRefused => Reply.Refused,
            _ => Reply.Unread
        });

        rig.Pass(20);

        Notice[] told = thenRefused ? [new Notice.CantHear(ListeningRig.At(3), ListeningRig.Both)] :
        [
            new Notice.CantHear(ListeningRig.At(1), NoticingSensors.Radar),
            new Notice.CantHear(ListeningRig.At(3), NoticingSensors.MotionSensor)
        ];
        Assert.That(rig.Told, Is.EqualTo(told));
    }

    /// <summary>
    /// The radar's yes counts for five seconds after its last reading, whatever the motion sensor says meanwhile. After
    /// that its next yes is a new movement, though its last one isn't ten seconds old.
    /// </summary>
    [TestCase(4.9, false)]
    [TestCase(6, true)]
    public async Task ASensorsOldAnswer_CountsFor5Seconds(double comes, bool isNew)
    {
        // The ask at 4 is answered late, when the first time is tried.
        await using var rig = new ListeningRig(now => now switch
        {
            0 => Reply.RadarYes,
            4 when !isNew => Reply.RadarYes.Late(comes - 4),
            < 6 => Reply.Read(motionSensor: false, radar: null),
            _ => Reply.RadarYes
        });

        rig.Pass(9);

        var later = new Notice.Movement(ListeningRig.At(comes), NoticingSensors.Radar);
        Notice[] movements = isNew ? [AtTheStart, later] : [AtTheStart];
        Assert.That(rig.Told.OfType<Notice.Movement>(), Is.EqualTo(movements));
    }

    /// <summary>
    /// A computer that sets its clock right changes nothing: two sensors that belong together still do, five seconds
    /// after its last yes the radar's next one is no news, and eleven seconds after it is.
    /// </summary>
    [TestCase(2, 1)]
    [TestCase(8, -1)]
    public async Task ATimeOfDayThatJumps_ChangesNoMovement(int jumpsAt, int hours)
    {
        await using var rig = new ListeningRig(now => now switch
        {
            1 or 6 or 17 => Reply.RadarYes,
            3 => Reply.Yes,
            _ => Reply.No
        });

        rig.Pass(jumpsAt);
        rig.Clock.Jump(TimeSpan.FromHours(hours));
        rig.Pass(20 - jumpsAt);

        Notice[] told =
        [
            new Notice.Movement(ListeningRig.At(1), NoticingSensors.Radar),
            new Notice.Joined(ListeningRig.At(1), NoticingSensors.MotionSensor),
            new Notice.Movement(ListeningRig.At(17).AddHours(hours), NoticingSensors.Radar)
        ];
        Assert.That(rig.Told, Is.EqualTo(told));
    }
}
