using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Presence.SensorOut;

/// <summary>
/// The board has said something and then says no more: whatever it said, the camera goes on noticing whoever comes
/// next, in the state its word left the camera in.
/// </summary>
public sealed class BoardsWordTests
{
    private SensorOutDrive _eye = null!;

    /// <summary>A controller that hasn't started, its sensors well.</summary>
    [SetUp]
    public void SetUp() => _eye = new SensorOutDrive();

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _eye.DisposeAsync();

    /// <summary>
    /// With the radar out, an event that waited is verified after a short fault, and the board says no more: three
    /// people three minutes apart are three events more.
    /// </summary>
    [Test]
    public async Task RadarOut_WhileAnEventThatWaitedIsVerified_ThreePeople_AreThreeEventsMore()
    {
        await _eye.BreakAsync(DevicePart.Radar);
        await _eye.Rig.StartWatchingAsync();
        await _eye.PassByAsync(2);
        await _eye.SayAsync(_eye.Opened[1], OutcomeKind.Accepted, Detection);
        await _eye.FailBrieflyAsync(thenIn: Verification);
        _eye.AssertOpened(2, Verification, drives: 1);

        await _eye.PassByAsync(3);

        _eye.AssertOpened(5, Verification, drives: 1);
    }

    /// <summary>
    /// With both sensors well, an event accepted only once its visitor was gone is verified, and the board says no
    /// more: three people a minute apart are three events more.
    /// </summary>
    [Test]
    public async Task BothWell_WhileAnEventThatWaitedIsVerified_ThreePeopleAMinuteApart_AreThreeEventsMore()
    {
        await _eye.Rig.StartWatchingAsync();
        await _eye.ComeAsync();
        await _eye.QuietAsync(TimeSpan.FromSeconds(12));
        await _eye.SayAsync(_eye.Opened[0], OutcomeKind.Accepted, Recovery);
        await _eye.QuietAsync(TimeSpan.FromSeconds(40));
        _eye.AssertOpened(1, Verification, drives: 0);

        for (var person = 0; person < 3; person++)
        {
            await _eye.ComeAsync();
            await _eye.QuietAsync(TimeSpan.FromSeconds(58));
        }

        _eye.AssertOpened(4, Verification, drives: 0);
    }

    /// <summary>
    /// With the radar out, the board is done with a visit it never accepted. The camera stays in Detection, and the
    /// next person is an event of their own.
    /// </summary>
    [TestCase(OutcomeKind.Finished)]
    [TestCase(OutcomeKind.NotConfirmed)]
    public async Task TheBoardIsDoneWithAVisitItNeverAccepted_AndTheNextPersonIsAnEvent(OutcomeKind word)
    {
        await _eye.BreakAsync(DevicePart.Radar);
        await _eye.Rig.StartWatchingAsync();
        await _eye.ComeAsync();
        await _eye.SayAsync(_eye.Opened[0], word, Detection);
        await _eye.LeaveAsync();
        _eye.AssertOpened(1, Detection);

        await _eye.ComeAsync();

        _eye.AssertOpened(2, Detection);
    }
}
