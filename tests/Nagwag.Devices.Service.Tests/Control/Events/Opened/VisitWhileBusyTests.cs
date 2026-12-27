using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Events.Opened;

/// <summary>
/// The ledger knows which visit has its event already, whether that event drives the camera or waits.
/// </summary>
public sealed class VisitWhileBusyTests
{
    private LedgerDrive _drive = null!;

    /// <summary>A camera waiting in Watching, with no event yet.</summary>
    [SetUp]
    public void SetUp() => _drive = LedgerDrive.Watching();

    /// <summary>The state's lease goes with the test.</summary>
    [TearDown]
    public void TearDown() => _drive.Dispose();

    /// <summary>
    /// A visit is new until its event is opened, by the wake that drives the camera and by a movement in Fault, whose
    /// event waits.
    /// </summary>
    [Test]
    public void AVisit_IsNew_OnlyUntilItsEventIsOpened()
    {
        var first = VisitOf(1);
        var second = VisitOf(2);

        var woken = _drive.Wake(first);
        var isFirstNew = _drive.Ledger.IsNewVisit(first);
        var isSecondNew = _drive.Ledger.IsNewVisit(second);

        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));
        _drive.Feed(StateInput.PresenceSensed(isNewVisit: true), second);
        var isSecondStillNew = _drive.Ledger.IsNewVisit(second);

        Assert.Multiple(() =>
        {
            Assert.That(isFirstNew, Is.False, "The first, once it woke the camera.");
            Assert.That(isSecondNew, Is.True, "The second, before it was noticed.");
            Assert.That(_drive.State, Is.EqualTo(Fault));
            Assert.That(_drive.Newest?.EventId, Is.Not.EqualTo(woken), "The second has an event of its own.");
            Assert.That(isSecondStillNew, Is.False, "The second, once its event waits.");
        });
    }

    /// <summary>The radar sees somebody at nine at night, in the visit with this number.</summary>
    private static Sighting VisitOf(long visit) => new(ControllerRig.NineAtNight, [DevicePart.Radar], visit);
}
