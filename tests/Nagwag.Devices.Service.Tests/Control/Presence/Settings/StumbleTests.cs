using Microsoft.Extensions.DependencyInjection;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.State;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Settings;

/// <summary>
/// Sensors that can't be read for a moment cost the same however soon the Eye says so: over the whole service, nobody
/// loses an event or has it later because one failed read is said, where three in a row were before.
/// </summary>
public sealed class StumbleTests
{
    /// <summary>How many readings there are in a second.</summary>
    private const int ASecond = 2;

    /// <summary>How many readings each person stays, and how many after them nobody is there.</summary>
    private const int Stay = 4 * ASecond, Quiet = 12 * ASecond;

    /// <summary>When the first person comes, and how many come, the last of them with nothing going wrong.</summary>
    private const int FirstComes = 3 * ASecond, People = 5;

    /// <summary>How long the sampler has, in real time, to stamp a reading somebody is in.</summary>
    private static readonly TimeSpan ToStamp = TimeSpan.FromMilliseconds(1);

    /// <summary>
    /// The same night at 1, 2 and 3 failed reads to tell: this many reads in a row fail as somebody comes, just before
    /// the next one, while the third stays and as the fourth leaves. Each person has the same event at the same
    /// reading, and the camera is in the same states.
    /// </summary>
    [Test]
    public async Task TheSameStumbles_GiveTheSameEvents_HoweverSoonTheyAreSaid(
        [Values(1, 2, 3)] int inARow, [Values] bool isRadarOut, [Values] bool isAPartsFault)
    {
        // Each night has a service and a clock of its own, so the three run side by side.
        var nights = await Task.WhenAll(new[] { 1, 2, 3 }.Select(failedReadsToTell =>
            NightOfAsync(failedReadsToTell, inARow, isRadarOut, isAPartsFault)));
        var (atOne, atTwo, atThree) = (nights[0], nights[1], nights[2]);

        Assert.Multiple(() =>
        {
            Assert.That(atOne.Events, Is.EqualTo(atThree.Events), "At one.");
            Assert.That(atTwo.Events, Is.EqualTo(atThree.Events), "At two.");
            Assert.That(atOne.States, Is.EqualTo(atThree.States), "The states at one.");
            Assert.That(atTwo.States, Is.EqualTo(atThree.States), "The states at two.");

            // A part's fault really is said sooner: every stumble at one, and at three only one that long. Any other
            // error has its line at the first failed read, whatever the setting.
            Assert.That(atOne.TimesSaid, Is.EqualTo(4));
            Assert.That(atThree.TimesSaid, Is.EqualTo(isAPartsFault && inARow < 3 ? 0 : 4));

            // Whoever comes has an event at the first reading that shows them, unless no sensor is left to show them.
            if (!isRadarOut || !isAPartsFault)
                Assert.That(atThree.Events, Is.EqualTo(FirstSightings(inARow)));
            else
                Assert.That(atThree.States, Has.Member(OperatingState.Fault));
        });
    }

    /// <summary>
    /// One failed read, said at once, takes no part down and doesn't bring Fault, and somebody in the one good reading
    /// between two failed ones has an event.
    /// </summary>
    [TestCase(1)]
    [TestCase(3)]
    public async Task TheOneGoodReading_BetweenTwoFailedOnes_StillCounts(int failedReadsToTell)
    {
        await using var eye = new UncountedDrive(new CameraScenario(
            new PretendCamera(), $"--Controller:FailedReadsToTell={failedReadsToTell}"));
        await eye.StartAsync();
        await ReadAsync(eye, Nobody(), failure: null);

        await ReadAsync(eye, UncountedDrive.Moving(), LostLink());
        await UntilAsync(() => failedReadsToTell > 1 || IsSaidToFail(eye), "The word that sampling fails");
        var trusted = eye.Scenario.Register.TrustOf(IPresenceSensor.Parts).Select(trust => trust.IsTrusted).ToList();
        var state = eye.Scenario.States.Current;
        var before = NewestOf(eye);
        await ReadAsync(eye, UncountedDrive.Moving(), failure: null);
        await ReadAsync(eye, Nobody(), LostLink());

        Assert.Multiple(() =>
        {
            Assert.That(trusted, Is.EqualTo(new[] { true, true }));
            Assert.That(state, Is.EqualTo(OperatingState.Watching));
            Assert.That(before, Is.Null, "A failed read notices nobody.");
            Assert.That(NewestOf(eye), Is.Not.Null, "The good reading was lost.");
        });
    }

    /// <summary>One night of five people, four of them with a stumble, at this many failed reads to tell.</summary>
    private static async Task<Night> NightOfAsync(
        int failedReadsToTell, int inARow, bool isRadarOut, bool isAPartsFault)
    {
        using var logs = new RecordingLogs();

        // With the radar out nobody is ever proved gone, so the time to a new visit is short enough for these people.
        await using var eye = new UncountedDrive(CameraScenario.Logged(
            new PretendCamera(), new PretendSpeaker(), logs,
            $"--Controller:FailedReadsToTell={failedReadsToTell}", "--Controller:NewVisitAfter=00:00:10"));
        await eye.StartAsync();
        if (isRadarOut)
        {
            eye.Scenario.Presence.Answer(
                new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse));
            await eye.CheckAsync();
        }

        var failing = FailingReads(inARow);
        var events = new List<int>();
        var states = new List<OperatingState>();
        DeviceEventId? newest = null;
        for (var at = 0; at < ComesAt(People); at++)
        {
            var failure = isAPartsFault
                ? new PartFailedException(DevicePart.HeatSensor, PartReason.NoResponse)
                : LostLink();
            var reading = IsThere(at) ? UncountedDrive.Moving() : Nobody();
            await ReadAsync(eye, reading, failing.Contains(at) ? failure : null);
            if (!IsThere(at))
                continue;

            states.Add(eye.Scenario.States.Current);
            if (NewestOf(eye) is { } id && id != newest)
            {
                newest = id;
                events.Add(at);
            }
        }

        var said = logs.Entries.Count(entry =>
            entry.Text.StartsWith("Presence sampling", StringComparison.Ordinal) &&
            entry.Level == Microsoft.Extensions.Logging.LogLevel.Warning);
        return new Night(events, states, said);
    }

    /// <summary>
    /// The sensors are read once and say this, or fail with this. While somebody is there, or a read fails, what the
    /// reading brought is there when this returns.
    /// </summary>
    private static async Task ReadAsync(UncountedDrive eye, PresenceReading reading, Exception? failure)
    {
        if (failure is null)
            eye.Scenario.Presence.StopFailing();
        else
            eye.Scenario.Presence.FailWith(failure);
        await eye.ReadForAsync(reading, TimeSpan.FromSeconds(1.0 / ASecond));
        if (failure is null && reading.Radar is not { Detected: true })
            return;

        // The reading is stamped a moment after it is taken, and only then has the controller anything to hear.
        await Task.Delay(ToStamp);
        await eye.SettleAsync();
    }

    /// <summary>The reading at which this person, counted from none, comes.</summary>
    private static int ComesAt(int person) => FirstComes + person * (Stay + Quiet);

    /// <summary>Whether somebody is there at this reading.</summary>
    private static bool IsThere(int at) => at >= FirstComes && (at - FirstComes) % (Stay + Quiet) < Stay;

    /// <summary>
    /// The readings that fail: as one comes, before the next, while the third stays, as the fourth leaves.
    /// </summary>
    private static HashSet<int> FailingReads(int inARow)
    {
        int[] starts = [ComesAt(0), ComesAt(1) - inARow, ComesAt(2) + 3, ComesAt(3) + Stay - 1];
        return [.. starts.SelectMany(start => Enumerable.Range(start, inARow))];
    }

    /// <summary>The first reading that shows each person, which for the first one is after the stumble.</summary>
    private static IEnumerable<int> FirstSightings(int inARow) =>
        Enumerable.Range(0, People).Select(person => ComesAt(person) + (person == 0 ? inARow : 0));

    /// <summary>An error that names no part, as a lost link brings.</summary>
    private static Exception LostLink() => new IOException("The link was lost.");

    /// <summary>The newest event the Eye opened, or none before the first.</summary>
    private static DeviceEventId? NewestOf(UncountedDrive eye) =>
        eye.Scenario.Server.Services.GetRequiredService<NewestEvent>().In(eye.Scenario.States.Current)?.EventId;

    /// <summary>Whether the Eye says now that its sensors can't be read.</summary>
    private static bool IsSaidToFail(UncountedDrive eye) =>
        eye.Scenario.Register.Report(eye.Scenario.States.Current, [],
                Contract.Health.Reporting.Switches.SwitchState.Off, newestEvent: null, PiWarmth.Unread).Monitoring
            .Any(fault => fault.Monitor == MonitoringKind.PresenceSampling);

    /// <summary>
    /// What came of a night: the readings that opened an event, the state at each reading somebody was there, and how
    /// often the log said the sensors can't be read.
    /// </summary>
    private sealed record Night(
        IReadOnlyList<int> Events, IReadOnlyList<OperatingState> States, int TimesSaid);
}
