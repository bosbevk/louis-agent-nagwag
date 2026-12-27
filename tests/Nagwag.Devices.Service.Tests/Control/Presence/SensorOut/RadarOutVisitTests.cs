using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Tests.Health.Noticed;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Presence.SensorOut;

/// <summary>
/// With the radar out and the motion sensor well, whoever passes is an event of their own, wherever the camera stood
/// when the radar broke, and one person who stays in view is one event.
/// </summary>
public sealed class RadarOutVisitTests
{
    /// <summary>How long one person stays in view in each state.</summary>
    private static readonly TimeSpan InEachState = TimeSpan.FromMinutes(1);

    /// <summary>How long a movement lasts that only one reading feels.</summary>
    private static readonly TimeSpan OneReading = new ControllerOptions().PresenceSamplePeriod;

    private SensorOutDrive _eye = null!;

    /// <summary>A controller that hasn't started, its sensors well.</summary>
    [SetUp]
    public void SetUp() => _eye = new SensorOutDrive();

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _eye.DisposeAsync();

    /// <summary>
    /// One person who stays in view while the board moves the camera from state to state is one event, and the log says
    /// that hearing them again changed nothing.
    /// </summary>
    [Test]
    public async Task OnePersonInView_ThroughThreeStates_IsOneEvent()
    {
        await _eye.BreakAsync(DevicePart.Radar);
        await _eye.Rig.StartWatchingAsync();

        await _eye.StayAsync(InEachState);
        var visit = _eye.Opened[0];
        await _eye.SayAsync(visit, OutcomeKind.Accepted, Verification);
        await _eye.StayAsync(InEachState);
        await _eye.SayAsync(visit, OutcomeKind.Confirmed, Tracking);
        await _eye.StayAsync(InEachState);

        Assert.Multiple(() =>
        {
            Assert.That(_eye.Rig.States.Current, Is.EqualTo(Tracking));
            Assert.That(_eye.Opened, Is.EqualTo(new[] { visit }));
            Assert.That(_eye.Rig.Logger.Lines.Select(line => line.Text), Has.Member(
                "No row took PresenceSensed in Verification, so the camera's state stays as it is."));
        });
    }

    /// <summary>The radar is out from the start: three people are three events, and the first drives.</summary>
    [Test]
    public async Task RadarOutFromTheStart_ThreePeople_AreThreeEvents()
    {
        await _eye.BreakAsync(DevicePart.Radar);
        await _eye.Rig.StartWatchingAsync();

        await _eye.PassByAsync(3);

        AssertOpened(3, drives: 0);
    }

    /// <summary>
    /// The radar breaks while the camera watches, after a visit that ended well: the three people after it are three
    /// events more, and the first of them drives.
    /// </summary>
    [Test]
    public async Task RadarBrokenInWatching_TheThreePeopleAfterIt_AreThreeEventsMore()
    {
        await _eye.Rig.StartWatchingAsync();
        await _eye.PassByAsync(1);
        Assert.That(_eye.Rig.States.Current, Is.EqualTo(Watching), "The first visit ended.");
        await _eye.BreakAsync(DevicePart.Radar);

        await _eye.PassByAsync(3);

        AssertOpened(4, drives: 1);
    }

    /// <summary>
    /// The radar breaks while somebody is in view: that visit and the two people after it are three events, and the
    /// first drives.
    /// </summary>
    [Test]
    public async Task RadarBrokenInDetection_TheVisitAndTheTwoPeopleAfterIt_AreThreeEvents()
    {
        await _eye.Rig.StartWatchingAsync();
        await _eye.ComeAsync();
        Assert.That(_eye.Rig.States.Current, Is.EqualTo(Detection), "Somebody woke the camera.");
        await _eye.BreakAsync(DevicePart.Radar);
        await _eye.LeaveAsync();

        await _eye.PassByAsync(2);

        AssertOpened(3, drives: 0);
    }

    /// <summary>
    /// The camera wakes on somebody who then moves for one reading each fifty seconds, seven times, with nothing felt
    /// in between: an event about every two minutes, not one a movement and not one in all. Nobody is said to be gone.
    /// </summary>
    [Test]
    public async Task OnePersonWhoMovesNowAndThen_IsAnEventAboutEveryTwoMinutes()
    {
        await _eye.BreakAsync(DevicePart.Radar);
        await _eye.Rig.StartWatchingAsync();
        await _eye.StayAsync(OneReading);
        // The sampler may stamp a single reading only after the controller has settled.
        await _eye.Rig.UntilAsync(Detection);
        var inDetection = _eye.Rig.States.Ticket;

        for (var movement = 0; movement < 7; movement++)
        {
            await _eye.QuietAsync(TimeSpan.FromSeconds(50) - OneReading);
            await _eye.StayAsync(OneReading);
        }

        AssertOpened(3, drives: 0);
        Assert.Multiple(() =>
        {
            Assert.That(_eye.Rig.States.Ticket, Is.EqualTo(inDetection), "One Detection all along.");
            Assert.That(_eye.Rig.SamplerLogger.Lines.Select(line => line.Text), Has.None.Contains(": gone,"));
        });
    }

    /// <summary>
    /// Somebody wakes the camera and moves once more 110 seconds later. Whoever comes 125 seconds after the wake is an
    /// event of their own all the same, and the first still drives.
    /// </summary>
    [Test]
    public async Task SomebodyTwoMinutesAfterTheEvent_IsAnEvent_ThoughSomebodyMovedInBetween()
    {
        await _eye.BreakAsync(DevicePart.Radar);
        await _eye.Rig.StartWatchingAsync();

        await _eye.StayAsync(OneReading);
        await _eye.QuietAsync(TimeSpan.FromSeconds(110) - OneReading);
        await _eye.StayAsync(OneReading);
        await _eye.QuietAsync(TimeSpan.FromSeconds(15) - OneReading);
        await _eye.StayAsync(OneReading);

        AssertOpened(2, drives: 0);
    }

    /// <summary>
    /// After three visits the health page says the camera is ready with its radar unavailable, and that the newest
    /// event is the third, which doesn't drive it.
    /// </summary>
    [Test]
    public async Task TheHealthPage_AfterThreeVisits_TellsOfTheThird_AndThatTheRadarIsOut()
    {
        await _eye.BreakAsync(DevicePart.Radar);
        await _eye.Rig.StartWatchingAsync();
        await _eye.PassByAsync(3);
        await using var served = await HealthPage.ServedAsync(_eye.Rig);

        var page = await served.ReadAsync();
        var newest = PageEvent.ReadFrom(page);
        var radar = page.GetProperty("parts").EnumerateArray()
            .Single(part => part.GetProperty("part").GetString() == "radar");

        AssertOpened(3, drives: 0);
        Assert.Multiple(() =>
        {
            Assert.That(page.GetProperty("readiness").GetString(), Is.EqualTo("ready"));
            Assert.That(radar.GetProperty("condition").GetString(), Is.EqualTo("unavailable"));
            Assert.That(newest?.EventId, Is.EqualTo(_eye.Opened[2].ToString()));
            Assert.That(newest?.NoticedBy, Is.EqualTo("heat_sensor"));
            Assert.That(newest?.IsDriving, Is.False, "It waits.");
        });
    }

    /// <summary>
    /// The camera opened this many events, stands in Detection, and this one of them, counted from none, drives it.
    /// </summary>
    private void AssertOpened(int count, int drives) => _eye.AssertOpened(count, Detection, drives);
}
