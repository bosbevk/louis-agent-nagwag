using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Drivers.Board.Heat.Hardware.Sysfs;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Tests.Health.Reporting;
using Nagwag.Devices.Service.Tests.Health.Reporting.Temperatures;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting.Warmth;

/// <summary>
/// The device its program puts together always has the real thermometer, and a computer with no such chip just says
/// that it can't be read.
/// </summary>
public sealed class FittedThermometerTests
{
    /// <summary>How long a test waits, in real time, for the server to answer or the camera to watch.</summary>
    private static readonly TimeSpan Patience = CameraScenario.Patience;

    /// <summary>
    /// On a computer that isn't a Pi the Eye watches with every part as well as ever. Its health says that the chip
    /// can't be read, and nothing in it is a pretend thermometer.
    /// </summary>
    [Test]
    public async Task OnAComputerWithNoSuchChip_ItIsUnreadable_AndTheEyeWatches()
    {
        // Asked of a real one of the test's own, so a device fitted with another can't talk the test out of looking.
        var chip = await new SysfsPiThermometer().ReadCelsiusAsync(CancellationToken.None);
        Assume.That(chip, Is.Null, "This computer has such a chip.");
        await using var service = CompositionTests.BuiltOnThisComputer(
            CameraComposition.Compose(CompleteCamera.Arguments([]), new PretendEventFlow()), out var server);
        var thermometer = service.Services.GetRequiredService<IPiThermometer>();

        await service.StartAsync();
        await using var client = await InMemoryDeviceHost.ConnectAsync(server);
        var page = await UntilWatchingAsync(async () =>
        {
            var read = await client.ReadResourceAsync(HealthResource.Address).AsTask().WaitAsync(Patience);
            return JsonElement.Parse(((TextResourceContents)read.Contents.Single()).Text);
        });

        var unwell = page.GetProperty("parts").EnumerateArray()
            .Where(part => part.GetProperty("condition").GetString() is "unavailable" or "degraded")
            .Select(part => part.GetProperty("part").GetString());
        var warmth = PageWarmth.ReadFrom(page);
        Assert.Multiple(() =>
        {
            Assert.That(thermometer, Is.TypeOf<SysfsPiThermometer>());
            Assert.That((warmth?.Measured, warmth?.Celsius, warmth?.Missing),
                Is.EqualTo(((bool?)false, (double?)null, "unreadable")));
            Assert.That(page.GetProperty("state").GetString(), Is.EqualTo("watching"));
            // The lights have no history folder here, as in the settings' own file, so they alone are locked out.
            Assert.That(unwell, Is.EqualTo(new[] { "infrared_lights" }));
            Assert.That(HealthResourceTests.PretendPartsIn(page), Is.EqualTo(new[]
            {
                "camera_module", "head_position", "radar", "heat_sensor", "thermal_sensor", "infrared_lights",
                "speaker", "board_link"
            }));
        });
    }

    /// <summary>The health, read again until the camera watches, or as it stands once the patience runs out.</summary>
    private static async Task<JsonElement> UntilWatchingAsync(Func<Task<JsonElement>> readAsync)
    {
        using var patience = new CancellationTokenSource(Patience);
        var page = await readAsync();
        while (page.GetProperty("state").GetString() != "watching" && !patience.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), CancellationToken.None);
            page = await readAsync();
        }

        return page;
    }
}
