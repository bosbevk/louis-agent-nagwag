using System.Diagnostics;
using System.Text.Json;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Events;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Health.Noticed;

/// <summary>
/// The health page, read by many at once while the camera changes its state as fast as it can: what the page tells of
/// the newest event always belongs to the state it tells beside it.
/// </summary>
public sealed class PageUnderChangeTests
{
    /// <summary>
    /// How many read the page at once, so the camera often changes in the middle of a read. With a single processor
    /// core it hardly ever does, and the race then finds nothing.
    /// </summary>
    private const int Readers = 8;

    /// <summary>
    /// How long the camera stays in Verification, in turns of an empty loop: long enough to be read there, and short
    /// enough for very many changes.
    /// </summary>
    private const int StayInVerification = 50;

    /// <summary>How long the race lasts. A page that is wrong ends it sooner.</summary>
    private static readonly TimeSpan RaceTime = TimeSpan.FromSeconds(3);

    /// <summary>How long a busy machine gets to read one page in Verification, or the race would say nothing.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>An event the radar noticed, which the board always accepts, so the camera verifies it.</summary>
    private static readonly Sighting Verified = new(ControllerRig.NineAtNight, [DevicePart.Radar], Visit: 1);

    /// <summary>
    /// An event the motion sensor noticed, which nobody ever accepts: it is lost first, or was noticed in Fault.
    /// </summary>
    private static readonly Sighting Lost = new(ControllerRig.NineAtNight, [DevicePart.HeatSensor], Visit: 2);

    /// <summary>
    /// Every event the camera verifies here is the newest one and was noticed by the radar. So a page in Verification
    /// says yes for the radar's event, and never the no, or the later event, that comes with the state after.
    /// </summary>
    [Test]
    public async Task InVerification_ThePageTellsOfTheEventThatIsVerified()
    {
        await using var rig = new ControllerRig();
        using var camera = LedgerDrive.Watching(logger: NullLogger<EventLedger>.Instance);
        var reading = new Reading(new HealthResource(rig.Register, camera.States, camera.NewestEvent, [],
            SwitchState.Off, PiWarmth.Pretend()));

        // Each reader has a thread of its own, since the pool hands out only a few at first.
        var readers = Enumerable.Range(0, Readers)
            .Select(_ => Task.Factory.StartNew(reading.ReadOn, TaskCreationOptions.LongRunning))
            .ToList();
        try
        {
            var time = Stopwatch.StartNew();
            while (reading.Wrong is null && (time.Elapsed < RaceTime || !reading.HasBegun) && time.Elapsed < Patience)
                LiveThroughThreeEvents(camera);
        }
        finally
        {
            reading.End();
            await Task.WhenAll(readers);
        }

        Assert.Multiple(() =>
        {
            Assert.That(reading.HasBegun, Is.True, "No page was read in Verification, so the race says nothing.");
            Assert.That(reading.Wrong, Is.Null, "In Verification, a page told of what comes with another state.");
        });
    }

    /// <summary>
    /// One event the camera verifies and lets go, one it loses before it could, and one it notices in Fault, which
    /// waits as the newest until the camera is back and wakes again.
    /// </summary>
    private static void LiveThroughThreeEvents(LedgerDrive camera)
    {
        camera.Feed(StateInput.PresenceSensed(isNewVisit: true), Verified);
        var visit = camera.Ledger.Driving!.Value;
        camera.Outcome(visit, OutcomeKind.Accepted);
        Thread.SpinWait(StayInVerification);
        camera.Outcome(visit, OutcomeKind.NotConfirmed);

        camera.Feed(StateInput.PresenceSensed(isNewVisit: true), Lost);
        camera.Feed(StateInput.PresenceGone(drivingEventAccepted: false));

        camera.Feed(StateInput.RequiredLost(afterFirstCheck: true));
        camera.Feed(StateInput.PresenceSensed(isNewVisit: true), Lost);
        camera.Feed(StateInput.FaultCleared());
        camera.Feed(StateInput.PartsReady(afterFirstCheck: true));
    }

    /// <summary>What the readers saw between them, until they are told to end.</summary>
    private sealed class Reading(HealthResource health)
    {
        private volatile PageEvent? _wrong;
        private volatile bool _hasBegun;
        private volatile bool _isOver;

        /// <summary>What a page in Verification told that belongs to another state, or nothing.</summary>
        public PageEvent? Wrong => _wrong;

        /// <summary>Whether a page was read in Verification at all.</summary>
        public bool HasBegun => _hasBegun;

        /// <summary>Tells every reader that the race is over.</summary>
        public void End() => _isOver = true;

        /// <summary>Reads the page again and again, straight from the resource, until the race is over.</summary>
        public void ReadOn()
        {
            while (!_isOver)
            {
                var page = ReadPage();
                if (page.GetProperty("state").GetString() != Verification.Wire())
                    continue;

                _hasBegun = true;
                var newest = PageEvent.ReadFrom(page);
                if (newest is not { IsDriving: true, NoticedBy: "radar" })
                    _wrong = newest ?? new PageEvent(null, null, "nobody", IsDriving: false);
            }
        }

        /// <summary>
        /// The page as it stands now. A client in between would leave far fewer reads in the same time.
        /// </summary>
        private JsonElement ReadPage()
        {
            var read = health.ReadAsync(null!).AsTask().GetAwaiter().GetResult();
            return JsonElement.Parse(((TextResourceContents)read.Contents.Single()).Text);
        }
    }
}
