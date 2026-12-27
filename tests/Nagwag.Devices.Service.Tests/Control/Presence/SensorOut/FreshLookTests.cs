using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Presence.SensorOut;

/// <summary>
/// With the radar out, whoever is sighted after the camera began to look afresh is a new visit, however soon they come:
/// after it watched again, after the board took back an event it had accepted, and after a cause of the alert ended.
/// </summary>
public sealed class FreshLookTests
{
    /// <summary>How long somebody who passes by is in view.</summary>
    private static readonly TimeSpan Passing = TimeSpan.FromSeconds(2);

    private SensorOutDrive _eye = null!;

    /// <summary>A camera that watches with its radar out.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _eye = new SensorOutDrive();
        await _eye.BreakAsync(DevicePart.Radar);
        await _eye.Rig.StartWatchingAsync();
    }

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _eye.DisposeAsync();

    /// <summary>
    /// The second visitor's event has its turn after a short fault, and somebody who comes a minute after that visitor
    /// has an event of their own, which waits.
    /// </summary>
    [Test]
    public async Task AfterAFault_WhileAnAcceptedEventDrives_TheNextVisitorHasAnEventThatWaits()
    {
        await _eye.PassByAsync(1);
        await _eye.ComeAsync();
        var second = _eye.Opened[1];
        await _eye.SayAsync(second, OutcomeKind.Accepted, Detection);
        await _eye.QuietAsync(TimeSpan.FromSeconds(20));
        await _eye.FailBrieflyAsync(thenIn: Verification);
        await _eye.QuietAsync(TimeSpan.FromSeconds(33));

        await _eye.ComeAsync();

        AssertOpened(3, stands: Verification);
        Assert.That(_eye.Rig.Ledger.Driving, Is.EqualTo(second));
    }

    /// <summary>
    /// In an alert that never ends, with a fault before each of ten visitors who come less than two minutes apart, each
    /// one is an event beside the first.
    /// </summary>
    [Test]
    public async Task InADangerNeverFinished_WithAFaultBeforeEach_TenVisitorsAreTenEventsMore()
    {
        await _eye.ComeAsync();
        await _eye.SayAsync(_eye.Opened[0], OutcomeKind.DangerConfirmed, Alert);

        for (var visitor = 0; visitor < 10; visitor++)
        {
            await _eye.QuietAsync(TimeSpan.FromSeconds(93));
            await _eye.FailBrieflyAsync(thenIn: Alert);
            await _eye.ComeAsync();
        }

        AssertOpened(11, stands: Alert);
    }

    /// <summary>
    /// The board accepts a visit in an alert and then takes it back, and somebody who comes half a minute after that
    /// visitor is an event more.
    /// </summary>
    [Test]
    public async Task AnAcceptedVisitNotConfirmed_MakesTheNextVisitorAnEventMore()
    {
        await _eye.SayAsync(AlertRequestId.New(), AlertControlKind.Request, Alert);
        await _eye.ComeAsync();
        await _eye.SayAsync(_eye.Opened[0], OutcomeKind.Accepted, Alert);
        await _eye.SayAsync(_eye.Opened[0], OutcomeKind.NotConfirmed, Alert);
        await _eye.QuietAsync(TimeSpan.FromSeconds(28));

        await _eye.ComeAsync();

        AssertOpened(2, stands: Alert);
    }

    /// <summary>
    /// The board accepts a visit in an alert and then takes it back while that visitor stays in view: they are exactly
    /// one event more, not one at each reading.
    /// </summary>
    [Test]
    public async Task AnAcceptedVisitNotConfirmed_IsOneEventMore_WhileTheVisitorStays()
    {
        await _eye.SayAsync(AlertRequestId.New(), AlertControlKind.Request, Alert);
        await _eye.ComeAsync();
        await _eye.SayAsync(_eye.Opened[0], OutcomeKind.Accepted, Alert);
        await _eye.SayAsync(_eye.Opened[0], OutcomeKind.NotConfirmed, Alert);

        await _eye.StayAsync(TimeSpan.FromSeconds(10));

        AssertOpened(2, stands: Alert);
    }

    /// <summary>
    /// The board says "not confirmed" of an event it never accepted, which takes nothing back: somebody who stays in
    /// view is no second event.
    /// </summary>
    [Test]
    public async Task AVisitNotConfirmed_ButNeverAccepted_IsNoEventMore()
    {
        await _eye.ComeAsync();
        await _eye.SayAsync(_eye.Opened[0], OutcomeKind.NotConfirmed, Detection);

        await _eye.StayAsync(TimeSpan.FromSeconds(30));

        AssertOpened(1, stands: Detection);
    }

    /// <summary>
    /// One of two requests for the alert ends, so the alert goes on, and somebody who comes half a minute after the
    /// last visitor is an event more.
    /// </summary>
    [Test]
    public async Task ARequestThatEnds_WithAnotherStillOpen_MakesTheNextVisitorAnEventMore()
    {
        var ends = AlertRequestId.New();
        await _eye.SayAsync(ends, AlertControlKind.Request, Alert);
        await _eye.SayAsync(AlertRequestId.New(), AlertControlKind.Request, Alert);
        await _eye.ComeAsync();
        await _eye.SayAsync(ends, AlertControlKind.Clear, Alert);
        await _eye.QuietAsync(TimeSpan.FromSeconds(28));

        await _eye.ComeAsync();

        AssertOpened(2, stands: Alert);
    }

    /// <summary>
    /// A danger is finished while a request keeps the alert on, and somebody who comes half a minute after the last
    /// visitor is an event more.
    /// </summary>
    [Test]
    public async Task ADangerThatIsFinished_WithARequestStillOpen_MakesTheNextVisitorAnEventMore()
    {
        await _eye.ComeAsync();
        await _eye.SayAsync(_eye.Opened[0], OutcomeKind.DangerConfirmed, Alert);
        await _eye.SayAsync(AlertRequestId.New(), AlertControlKind.Request, Alert);
        // Somebody in view is said once in the new state, so their two minutes count from there.
        await _eye.StayAsync(Passing);
        await _eye.SayAsync(_eye.Opened[0], OutcomeKind.Finished, Alert);
        await _eye.QuietAsync(TimeSpan.FromSeconds(28));

        await _eye.ComeAsync();

        AssertOpened(2, stands: Alert);
    }

    /// <summary>The camera opened this many events, each with its own id, and stands in this state.</summary>
    private void AssertOpened(int count, OperatingState stands)
    {
        var opened = _eye.Opened;
        Assert.Multiple(() =>
        {
            Assert.That(opened, Has.Count.EqualTo(count));
            Assert.That(opened, Is.Unique);
            Assert.That(_eye.Rig.States.Current, Is.EqualTo(stands));
            Assert.That(_eye.Rig.OverdueLogger.Lines, Is.Empty, "No call ran past its deadline.");
        });
    }
}
