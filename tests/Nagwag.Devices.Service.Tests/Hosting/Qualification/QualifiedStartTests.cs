using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Messages.Start;

namespace Nagwag.Devices.Service.Tests.Hosting.Qualification;

/// <summary>
/// The service's start with the lights fitted: they are qualified once the addresses are checked and before the gate
/// opens, a refused start asserts their inhibit first and qualifies nothing, and a deadline the clock can't keep stops
/// the start.
/// </summary>
[NonParallelizable]
public sealed class QualifiedStartTests
{
    /// <summary>A started service has qualified its lights.</summary>
    [Test]
    public async Task AStart_QualifiesTheLights()
    {
        var lights = new HeldLights(held: false);

        await using var service = await InMemoryDeviceService.StartAsync(parts =>
            CompleteCamera.Give(parts, new PretendCamera()).WithInfraredLights(_ => lights));

        Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "qualified" }));
    }

    /// <summary>A start refused at the address check asserts the lights' inhibit and qualifies nothing.</summary>
    [Test]
    public async Task ARefusedStart_InhibitsTheLights_AndQualifiesNothing()
    {
        var lights = new HeldLights(held: false);
        await using var service = CompleteCamera.Create(new PretendCamera())
            .WithInfraredLights(_ => lights)
            .WithWebHost(web => web.UseTestServer())
            .Build();

        var refused = await CaughtAsync(service.StartAsync());

        Assert.Multiple(() =>
        {
            Assert.That(refused?.Message,
                Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.NoAddressToCheck)));
            Assert.That(lights.Asked, Is.EqualTo(new[] { "inhibit" }));
        });
    }

    /// <summary>A deadline the device's clock can't make is refused, and one it can make passes.</summary>
    [TestCase("00:00:00", false)]
    [TestCase("00:00:10", true)]
    public void TheDeadline_IsChecked(string deadline, bool passes)
    {
        var options = new QualificationOptions { Deadline = TimeSpan.Parse(deadline) };

        var result = new QualificationOptionsValidator().Validate(null, options);

        Assert.That(result.Succeeded, Is.EqualTo(passes));
    }

    /// <summary>What a call threw, or nothing when it finished.</summary>
    private static async Task<Exception?> CaughtAsync(Task call)
    {
        try
        {
            await call;
            return null;
        }
        catch (Exception thrown)
        {
            return thrown;
        }
    }
}
