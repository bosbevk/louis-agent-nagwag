using System.Text.Json;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Tests.State;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Health.Waking;

/// <summary>
/// The whole camera, as it is served, tells on its health page what noticed something last and when, and never that
/// somebody is there.
/// </summary>
public sealed class LastWakingOnThePageTests
{
    /// <summary>When a scenario's clock stands after its first sample: half a second past nine at night.</summary>
    private const string FirstSample = "2026-12-07T21:00:00.5Z";

    /// <summary>
    /// A walk past the radar is on the page with an id of its own, the time of that reading and the radar's name. A
    /// second one after the quiet, felt by the motion sensor, has another id, its own time and that sensor's name.
    /// </summary>
    [Test]
    public async Task APretendWalk_IsOnThePage_WithItsIdTimeAndSensor()
    {
        await using var scenario = new CameraScenario();
        await scenario.StartWatchingAsync();
        await using var page = new HealthPage(scenario.Client);

        await scenario.WalkToDetectionAsync();
        var first = await page.UntilAnotherAsync(before: null);

        // Quiet for the ten seconds that end a visit and the thirty of the clear period, so the camera watches again.
        scenario.Presence.Sense(Nobody());
        await scenario.PassTimeAsync(TimeSpan.FromSeconds(45));
        await scenario.UntilAsync(Watching);

        scenario.Presence.Sense(Warmth);
        await scenario.PassTimeAsync(TimeSpan.FromMilliseconds(500));
        var second = await page.UntilAnotherAsync(first);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(new PageWaking(first?.EventId, FirstSample, "radar", IsDriving: true)));
            Assert.That(Guid.TryParse(first?.EventId, out var id) && id != Guid.Empty, Is.True, first?.EventId);
            Assert.That(second, Is.EqualTo(
                new PageWaking(second?.EventId, "2026-12-07T21:00:46Z", "heat_sensor", IsDriving: true)));
            Assert.That(second?.EventId, Is.Not.EqualTo(first?.EventId));
        });
    }

    /// <summary>
    /// Before the first event the page says there was none, in so many words, and so it does again after a restart,
    /// whatever was noticed before it.
    /// </summary>
    [Test]
    public async Task BeforeAnyEvent_AndAfterARestart_ItIsEmpty()
    {
        JsonElement before;
        PageWaking? walked;
        await using (var scenario = new CameraScenario())
        {
            await scenario.StartWatchingAsync();
            await using var page = new HealthPage(scenario.Client);
            before = await page.ReadAsync();
            await scenario.WalkToDetectionAsync();
            walked = await page.UntilAnotherAsync(before: null);
        }

        await using var restarted = new CameraScenario();
        await restarted.StartWatchingAsync();
        await using var pageAfter = new HealthPage(restarted.Client);
        var after = await pageAfter.ReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(WakingKindIn(before), Is.EqualTo(JsonValueKind.Null));
            Assert.That(walked, Is.Not.Null, "There was something for the restart to forget.");
            Assert.That(WakingKindIn(after), Is.EqualTo(JsonValueKind.Null));
        });
    }

    /// <summary>
    /// The page tells of an event's id, its time, its sensors and whether it drives the Eye, and has no other word on
    /// it, so nothing there reads as somebody being there.
    /// </summary>
    [Test]
    public async Task ItNeverSaysSomebody()
    {
        await using var scenario = new CameraScenario();
        await scenario.StartInDetectionAsync();
        await using var page = new HealthPage(scenario.Client);
        await page.UntilAnotherAsync(before: null);

        var waking = (await page.ReadAsync()).GetProperty("lastWaking");

        string[] words = waking.ValueKind == JsonValueKind.Object
            ? [.. waking.EnumerateObject().Select(word => word.Name)]
            : [];
        Assert.That(words, Is.EqualTo(new[] { "eventId", "noticedAtUtc", "noticedBy", "isDriving" }));
    }

    /// <summary>What the page writes for the newest event: a null is a word, and leaving it out is none.</summary>
    private static JsonValueKind WakingKindIn(JsonElement page) =>
        page.TryGetProperty("lastWaking", out var waking) ? waking.ValueKind : JsonValueKind.Undefined;

    /// <summary>The motion sensor feels something and the radar doesn't.</summary>
    private static PresenceReading Warmth => new(new RadarReading(false, 0), new HeatReading(true));
}
