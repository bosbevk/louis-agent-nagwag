using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Health;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Control.Events;

/// <summary>
/// The camera's state and its ledger, driven as the controller does drive them: the ledger follows every row the table
/// takes, one that keeps the state too, and whatever it answers is fed in its turn, one at a time, in order.
/// </summary>
internal sealed class LedgerDrive : IDisposable
{
    /// <summary>The area every event of this camera is made in.</summary>
    public const string Area = "front-yard";

    /// <summary>How often somebody woke the camera, each a visit of their own.</summary>
    private long _wakes;

    /// <summary>
    /// A camera in Boot with an empty ledger, over this store of closed requests or a new one. Its lines are kept in
    /// <see cref="Logger" /> when the test gives no logger of its own, and it quickens the pace the test gives.
    /// </summary>
    public LedgerDrive(ClosedRequests? closed = null, ILogger<EventLedger>? logger = null, CallersPace? pace = null) =>
        Ledger = new EventLedger(Area, closed ?? new ClosedRequests(), NewestEvent, pace ?? OpenPace.Create(), States,
            logger ?? Logger);

    /// <summary>The ledger under test.</summary>
    public EventLedger Ledger { get; }

    /// <summary>The camera's states, which the health page is read under.</summary>
    public CameraStates States { get; } = new(TimeProvider.System);

    /// <summary>The newest event the ledger opened, which it alone writes.</summary>
    public NewestEvent NewestEvent { get; } = new();

    /// <summary>The newest event, as a reader of the health page gets it in the state the camera is in now.</summary>
    public NoticedEvent? Newest => NewestEvent.In(State);

    /// <summary>What the ledger logged.</summary>
    public RecordingLogger<EventLedger> Logger { get; } = new();

    /// <summary>The state the camera is in now.</summary>
    public OperatingState State => States.Current;

    /// <summary>
    /// A camera that has passed Boot and waits in Watching, over this store of closed requests and this logger, or new
    /// ones.
    /// </summary>
    public static LedgerDrive Watching(ClosedRequests? closed = null, ILogger<EventLedger>? logger = null)
    {
        var drive = new LedgerDrive(closed, logger);
        drive.Feed(StateInput.PartsReady(afterFirstCheck: true));
        return drive;
    }

    /// <summary>
    /// Someone new is sensed, by the radar at nine at night when the test doesn't say, and the new event that wakes the
    /// camera is its id.
    /// </summary>
    public DeviceEventId Wake(Sighting? sighting = null)
    {
        _wakes++;
        Feed(StateInput.PresenceSensed(isNewVisit: true),
            sighting ?? new Sighting(ControllerRig.NineAtNight, [DevicePart.Radar], Visit: _wakes));

        Assert.That(Ledger.Driving, Is.Not.Null, "The wake opened no driving event.");
        return Ledger.Driving!.Value;
    }

    /// <summary>The flow brings an outcome for this event, in the camera's area.</summary>
    public void Outcome(DeviceEventId id, OutcomeKind kind) =>
        Read(new FlowInput.EventOutcome(id, Area, kind));

    /// <summary>The flow brings an alert control.</summary>
    public void Control(AlertRequestId id, AlertControlKind kind) => Read(new FlowInput.AlertControl(id, kind));

    /// <summary>The flow brings this input, and every input the ledger answers with is fed.</summary>
    public void Read(FlowInput input)
    {
        foreach (var answer in Ledger.Read(input, States.Current))
            Feed(answer);
    }

    /// <summary>
    /// Feeds an input to the table, with the sighting that made it, if one did. The ledger follows the row the table
    /// takes, one that keeps the state too, and whatever it answers is fed next, before anything else.
    /// </summary>
    public void Feed(StateInput input, Sighting? sighting = null)
    {
        if (!States.TryChange(input, out var transition))
            return;

        foreach (var next in Ledger.Follow(input, transition, sighting))
            Feed(next);
    }

    /// <summary>The state's lease goes with the drive.</summary>
    public void Dispose() => States.Dispose();
}
