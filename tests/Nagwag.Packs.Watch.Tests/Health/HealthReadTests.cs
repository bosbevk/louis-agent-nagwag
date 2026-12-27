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

    /// <summary>Two reads that can't be of one Eye, each way round.</summary>
    private static readonly TestCaseData[] OtherEyes =
    [
        new TestCaseData(Pretend, Eye(OperatingState.Watching)).SetName("AnotherEye(pretend, then real)"),
        new TestCaseData(Eye(OperatingState.Watching), Pretend).SetName("AnotherEye(real, then pretend)"),
        new TestCaseData(Pretend, TakesPhotos).SetName("AnotherEye(photo switch off, then on)"),
        new TestCaseData(TakesPhotos, Pretend).SetName("AnotherEye(photo switch on, then off)"),
        new TestCaseData(Pretend, CantReadItsSwitch).SetName("AnotherEye(photo switch off, then unreadable)"),
        new TestCaseData(Pretend, Unread).SetName("AnotherEye(read, then unread)"),
        new TestCaseData(Unread, Pretend).SetName("AnotherEye(unread, then read)")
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

    /// <summary>A read of an Eye in this state with these parts pretend and its picture switch off.</summary>
    private static HealthRead Eye(OperatingState state, params DevicePart[] pretend) =>
        HealthRead.Of(new HealthReply(state, Readiness.Ready, [], null, [], pretend, SwitchState.Off,
            NewestEvent: null, PiWarmth.Unread));
}
