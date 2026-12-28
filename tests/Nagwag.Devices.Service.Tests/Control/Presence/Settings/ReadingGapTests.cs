using System.Diagnostics;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;
using Nagwag.Devices.Service.Tests.State;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Settings;

/// <summary>
/// Two readings may be two sample periods apart and still prove a door quiet, so sensors that take their whole second
/// to answer still tell two visitors apart.
/// </summary>
public sealed class ReadingGapTests
{
    /// <summary>The longest a read may take and still come in time: just under its second.</summary>
    private static readonly TimeSpan WholeSecond = TimeSpan.FromMilliseconds(999);

    /// <summary>When the first one has gone, and when the second comes.</summary>
    private static readonly TimeSpan GoneAt = TimeSpan.FromSeconds(20), NextComesAt = TimeSpan.FromSeconds(60);

    /// <summary>The deadlines of the other calls the device makes by itself: a check and a turn.</summary>
    private static readonly TimeSpan[] OtherDeadlines =
        [new HealthOptions().CheckDeadline, new CameraOptions().AimDeadline];

    /// <summary>
    /// The whole service on reads that each take their whole second: one person who has gone after 20 seconds and
    /// another who comes at 60 are two visits, however soon a failed read is said.
    /// </summary>
    [Test]
    public async Task OnReadsOfAWholeSecond_TwoPeople_AreTwoVisits([Values(1, 2, 3)] int failedReadsToTell)
    {
        var scenario = new CameraScenario(
            new PretendCamera(), $"--Controller:FailedReadsToTell={failedReadsToTell}");
        await using var eye = new UncountedDrive(scenario);
        await eye.StartAsync();
        using var reads = new SlowReads(scenario);

        await reads.PassUntilAsync(UncountedDrive.Moving(), GoneAt);
        var first = await NewestAsync(eye);
        await reads.PassUntilAsync(Nobody(), NextComesAt);
        await reads.PassUntilAsync(UncountedDrive.Moving(), NextComesAt + TimeSpan.FromSeconds(3));
        var next = await NewestAsync(eye);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Not.Null, "The first one was written down.");
            Assert.That(next?.EventId, Is.Not.EqualTo(first?.EventId), "The second one was taken for the first.");
            Assert.That(next?.NoticedAtUtc - first?.NoticedAtUtc, Is.LessThan(TimeSpan.FromSeconds(62)));
        });
    }

    /// <summary>The newest event on the health page, once the controller has taken all it was told.</summary>
    private static async Task<NoticedEvent?> NewestAsync(UncountedDrive eye)
    {
        await eye.SettleAsync();
        return (await eye.PageAsync()).NewestEvent;
    }

    /// <summary>
    /// Reads of the sensors that each take their whole second and follow each other at once. Each waits for the test,
    /// so the clock never runs ahead of the camera's own work.
    /// </summary>
    private sealed class SlowReads : IDisposable
    {
        private readonly CameraScenario _scenario;
        private readonly SemaphoreSlim _next = new(0);
        private volatile bool _isOver;
        private TimeSpan _passed;

        /// <summary>Slows every read of this scenario's sensors from now on.</summary>
        public SlowReads(CameraScenario scenario)
        {
            _scenario = scenario;
            scenario.Presence.DuringRead(TakeAWholeSecond);
        }

        /// <summary>The sensors read this until so much time has passed since the first slow read.</summary>
        public async Task PassUntilAsync(PresenceReading reading, TimeSpan since)
        {
            // The first read is due only once a sample period has passed. Each one after it is due as the last ends.
            if (_passed == TimeSpan.Zero)
            {
                await UntilTimersRanAsync(_scenario.Clock);
                _scenario.Clock.Advance(new ControllerOptions().PresenceSamplePeriod);
            }

            while (_passed < since)
            {
                await UntilNoOtherCallRunsAsync();
                _scenario.Presence.Sense(reading);
                var taken = _scenario.Presence.Taken;
                _next.Release();
                await UntilAsync(() => _scenario.Presence.Taken > taken, "A slow read");
                _passed += WholeSecond;
            }
        }

        /// <summary>Lets the read that waits go, and every read after it, so the service can stop.</summary>
        public void Dispose()
        {
            _isOver = true;
            _next.Release();
        }

        /// <summary>One read: it waits for the test, and then a second goes by.</summary>
        private void TakeAWholeSecond()
        {
            if (_isOver)
                return;

            _next.Wait();
            if (!_isOver)
                _scenario.Clock.Advance(WholeSecond);
        }

        /// <summary>Waits for a check or a turn at work, since the clock moved past it would make it late.</summary>
        private async Task UntilNoOtherCallRunsAsync()
        {
            var waited = Stopwatch.StartNew();
            while (OtherDeadlines.Any(_scenario.Clock.Runs))
            {
                Assert.That(waited.Elapsed, Is.LessThan(CameraScenario.Patience), "The call at work never ended.");
                await Task.Yield();
            }
        }
    }
}
