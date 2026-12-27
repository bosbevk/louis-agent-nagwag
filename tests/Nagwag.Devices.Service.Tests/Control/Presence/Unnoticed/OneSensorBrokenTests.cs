using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Presence.Wiring;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;

/// <summary>
/// The whole service with the real driver on the real clock, over the pretend lines and radar: with one presence sensor
/// broken for good, the other goes on noticing, and the device goes on saying it is ready.
/// </summary>
public sealed class OneSensorBrokenTests
{
    /// <summary>How long a test waits, in real time, for anything it waits on.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>How long after a sensor breaks somebody walks past, well after the break shows.</summary>
    private static readonly TimeSpan BeforeSomebodyComes = TimeSpan.FromSeconds(4);

    /// <summary>How often the health page is looked at.</summary>
    private static readonly TimeSpan BetweenLooks = TimeSpan.FromMilliseconds(100);

    /// <summary>Where the wiring's own defaults put the two lines.</summary>
    private static readonly PresenceWiringOptions Wiring = new();

    /// <summary>
    /// The motion sensor's line can't be read, or the radar's frames stop. The page says ready all along, and somebody
    /// who then walks past the other sensor is written down, noticed by that one alone.
    /// </summary>
    [TestCase(DevicePart.HeatSensor, DevicePart.Radar)]
    [TestCase(DevicePart.Radar, DevicePart.HeatSensor)]
    public async Task OneSensorBroken_TheEyeStaysReady_AndTheOtherNoticesWhoWalksPast(
        DevicePart broken, DevicePart good)
    {
        var lines = new PretendSensorLines();
        var port = new PretendRadarPort();
        await using var service = CompositionTests.Built(CompositionTests.RealPresence(lines, port), out var server);
        var states = service.Services.GetRequiredService<CameraStates>();
        var register = service.Services.GetRequiredService<HealthRegister>();
        var presence = service.Services.GetRequiredService<IPresenceSensor>();
        var looks = new List<HealthReply>();
        HealthReply? before = null;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await ControllerRig.UntilAsync(() => states.Current == Watching, "The camera's watch");
            await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
            HeardRadar? radar = await HeardRadar.StartAsync(port, presence);
            try
            {
                await register.RefreshAsync(CancellationToken.None).WaitAsync(Patience);
                if (broken == DevicePart.Radar)
                {
                    await radar.DisposeAsync();
                    radar = null;
                }
                else
                    lines.Line(Wiring.HeatSensorPin).FailReads();

                var since = Stopwatch.StartNew();
                while (since.Elapsed < BeforeSomebodyComes)
                    await LookAsync(client, looks);
                before = looks[^1];

                // The walker is the other sensor's own line going high, the radar's or the motion sensor's.
                var walker = lines.Line(good == DevicePart.Radar ? Wiring.RadarOutPin : Wiring.HeatSensorPin);
                walker.Set(true);
                var coming = Stopwatch.StartNew();
                while (looks[^1].NewestEvent is null)
                {
                    Assert.That(coming.Elapsed, Is.LessThan(Patience), "Nobody was written down.");
                    await LookAsync(client, looks);
                }

                walker.Set(false);
            }
            finally
            {
                if (radar is not null)
                    await radar.DisposeAsync();
            }
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(looks.Select(look => (look.Readiness, look.Monitoring.Count)).Distinct().ToArray(),
                Is.EqualTo(new[] { (Readiness.Ready, 0) }));
            Assert.That(looks.Select(look => look.State), Has.None.EqualTo(Fault));
            Assert.That(before?.Parts.Single(health => health.Part == broken).Condition,
                Is.EqualTo(PartCondition.Unavailable));
            Assert.That(before?.NewestEvent, Is.Null);
            Assert.That(looks[^1].NewestEvent?.NoticedBy, Is.EqualTo(new[] { good }));
        });
    }

    /// <summary>Waits a moment, then keeps what the health page says.</summary>
    private static async Task LookAsync(McpClient client, List<HealthReply> looks)
    {
        await Task.Delay(BetweenLooks);
        looks.Add(await UncountedDrive.ReadPageAsync(client).WaitAsync(Patience));
    }
}
