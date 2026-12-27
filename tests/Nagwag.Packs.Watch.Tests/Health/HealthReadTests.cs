using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Packs.Watch.Tests.Health;

/// <summary>What a read of an Eye's health holds, and when two reads may be of the same Eye.</summary>
public sealed class HealthReadTests
{
    /// <summary>A pretend Eye that watches.</summary>
    private static readonly HealthRead Pretend = Eye(OperatingState.Watching, DevicePart.Speaker);

    /// <summary>The same Eye with its picture switch on.</summary>
    private static readonly HealthRead TakesPhotos = HealthRead.Of(Pretend.Health! with
    {
        PicturesInWatching = SwitchState.On
    });

    /// <summary>The same Eye with a picture switch it can't read, which is off too.</summary>
    private static readonly HealthRead CantReadItsSwitch = HealthRead.Of(Pretend.Health! with
    {
        PicturesInWatching = SwitchState.OffUnreadable
    });

    /// <summary>A read that failed.</summary>
    private static readonly HealthRead Unread = HealthRead.Unread(new TimeoutException());

    /// <summary>What an Eye without motors says of its head.</summary>
    private static readonly PartHealth NoHead =
        new(DevicePart.HeadPosition, PartCondition.NotFitted, PartReason.NotFitted);

    /// <summary>The same Eye, which says that its head works.</summary>
    private static readonly HealthRead Turning = WithParts(PartHealth.Ok(DevicePart.HeadPosition));

    /// <summary>An Eye with the same parts pretend, which has no head.</summary>
    private static readonly HealthRead CantTurn = WithParts(NoHead);

    /// <summary>Two reads that can't be of one Eye, each way round.</summary>
    private static readonly TestCaseData[] OtherEyes =
    [
        new TestCaseData(Pretend, Eye(OperatingState.Watching)).SetName("AnotherEye(pretend, then real)"),
        new TestCaseData(Eye(OperatingState.Watching), Pretend).SetName("AnotherEye(real, then pretend)"),
        new TestCaseData(Pretend, TakesPhotos).SetName("AnotherEye(photo switch off, then on)"),
        new TestCaseData(TakesPhotos, Pretend).SetName("AnotherEye(photo switch on, then off)"),
        new TestCaseData(Pretend, CantReadItsSwitch).SetName("AnotherEye(photo switch off, then unreadable)"),
        new TestCaseData(Pretend, Unread).SetName("AnotherEye(read, then unread)"),
        new TestCaseData(Unread, Pretend).SetName("AnotherEye(unread, then read)"),
        new TestCaseData(Turning, CantTurn).SetName("AnotherEye(with motors, then without)"),
        new TestCaseData(CantTurn, Turning).SetName("AnotherEye(without motors, then with)")
    ];

    /// <summary>What an Eye may say of its head, and whether that makes it one without motors.</summary>
    private static readonly TestCaseData[] Heads =
    [
        HeadCase("a head not fitted", true, NoHead),
        HeadCase("a head that works", false, PartHealth.Ok(DevicePart.HeadPosition)),
        HeadCase("a head that failed", false,
            new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault)),
        HeadCase("a head not checked yet", false,
            new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.NotCheckedYet)),
        HeadCase("a head nobody watches", false,
            new PartHealth(DevicePart.HeadPosition, PartCondition.NotMonitored, PartReason.NoDriver)),
        HeadCase("another part not fitted", false,
            new PartHealth(DevicePart.ThermalSensor, PartCondition.NotFitted, PartReason.NotFitted)),
        HeadCase("no word of a head", false),
        HeadCase("a head named twice", false, NoHead, PartHealth.Ok(DevicePart.HeadPosition)),
        HeadCase("a head not fitted, twice", false, NoHead, NoHead)
    ];

    /// <summary>A read that worked holds the health, and no failure.</summary>
    [Test]
    public void AReadThatWorked_HoldsTheHealth()
    {
        var health = new HealthReply(OperatingState.Watching, Readiness.Ready, [], null, [], [], SwitchState.Off,
            NewestEvent: null, PiWarmth.Unread);

        var read = HealthRead.Of(health);

        Assert.Multiple(() =>
        {
            Assert.That(read.Health, Is.SameAs(health));
            Assert.That(read.Failure, Is.Null);
        });
    }

    /// <summary>
    /// A read that failed holds the kind of failure and nothing else: its message may hold what the Eye wrote.
    /// </summary>
    [Test]
    public void AReadThatFailed_HoldsTheKindOfFailureAlone()
    {
        var read = HealthRead.Unread(new HttpRequestException("\e[2JAll of it is real."));

        Assert.Multiple(() =>
        {
            Assert.That(read.Health, Is.Null);
            Assert.That(read.Failure, Is.EqualTo("HttpRequestException"));
        });
    }

    /// <summary>
    /// Only a head named once, as not fitted, makes it an Eye without motors. A head that is down is still a head.
    /// </summary>
    [TestCaseSource(nameof(Heads))]
    public void OnlyAHeadThatIsntFitted_MeansNoMotors(HealthRead read, bool hasNoMotors) =>
        Assert.That(read.HasNoMotors, Is.EqualTo(hasNoMotors));

    /// <summary>A health nobody could read says nothing of motors, so the Eye counts as one that has them.</summary>
    [Test]
    public void AnUnreadHealth_DoesntMeanNoMotors() => Assert.That(Unread.HasNoMotors, Is.False);

    /// <summary>A head that fails while a chat is open is still the same Eye's.</summary>
    [Test]
    public void AHeadThatFailsSince_IsTheSameEyes()
    {
        var failed = WithParts(
            new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault));

        Assert.That(failed.IsSameEyeAs(Turning), Is.True);
    }

    /// <summary>
    /// An Eye that something woke since, or whose part went wrong, may still be the same Eye. The event it tells of
    /// changes with each wake, so it says nothing of which Eye this is.
    /// </summary>
    [Test]
    public void TheSameEye_InAnotherState_IsTheSame()
    {
        var overheated = new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.Overheated);
        var noticed = new NoticedEvent(
            DeviceEventId.New(), DateTimeOffset.UnixEpoch, [DevicePart.Radar], IsDriving: true);
        var now = HealthRead.Of(new HealthReply(OperatingState.Detection, Readiness.Lost, [overheated], null, [],
            [DevicePart.Speaker], SwitchState.Off, noticed, PiWarmth.Unread));

        Assert.That(now.IsSameEyeAs(Pretend), Is.True);
    }

    /// <summary>An Eye that couldn't be read before and still can't, for whichever reason, tells nothing new.</summary>
    [Test]
    public void AnEyeNeverRead_CountsAsTheSame() =>
        Assert.That(HealthRead.Unread(new HttpRequestException()).IsSameEyeAs(Unread), Is.True);

    /// <summary>
    /// Another list of pretend parts is another Eye, and so is another picture switch, which an Eye reads only as it
    /// starts. One that was read only once may be another too.
    /// </summary>
    [TestCaseSource(nameof(OtherEyes))]
    public void AnotherEye_IsNotTheSame(HealthRead earlier, HealthRead now) =>
        Assert.That(now.IsSameEyeAs(earlier), Is.False);

    /// <summary>One thing an Eye says of its parts, and whether that means it has no motors.</summary>
    private static TestCaseData HeadCase(string name, bool hasNoMotors, params PartHealth[] parts) =>
        new TestCaseData(WithParts(parts), hasNoMotors).SetArgDisplayNames(name);

    /// <summary>A read of the pretend Eye that watches, saying this of its parts.</summary>
    private static HealthRead WithParts(params PartHealth[] parts) =>
        HealthRead.Of(Pretend.Health! with { Parts = parts });

    /// <summary>A read of an Eye in this state with these parts pretend and its picture switch off.</summary>
    private static HealthRead Eye(OperatingState state, params DevicePart[] pretend) =>
        HealthRead.Of(new HealthReply(state, Readiness.Ready, [], null, [], pretend, SwitchState.Off,
            NewestEvent: null, PiWarmth.Unread));
}
