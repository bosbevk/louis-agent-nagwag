using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Events;

namespace Nagwag.Devices.Service.Tests.Hosting;

/// <summary>
/// The camera's composition, the one both its program and the test's failing host build from: every part is given,
/// so each serves its tool, and the board's flow it is handed is the one the camera's controller opens.
/// </summary>
[NonParallelizable]
public class CameraCompositionTests
{
    /// <summary>
    /// Built from the composition, the service serves every part's tool, and its controller opens the flow it was
    /// given.
    /// </summary>
    [Test]
    public async Task TheComposition_GivesEveryPart_AndTheFlowItIsHanded()
    {
        var flow = new FlowReaderTests.ScriptedFlow();
        await using var service = CameraComposition.Compose(CompleteCamera.Arguments([]), flow)
            .WithWebHost(web => web.UseTestServer())
            .Build();
        var server = InMemoryDeviceService.TellAddresses(service, InMemoryDeviceService.LoopbackAddresses);
        await service.StartAsync();
        await using var client = await InMemoryDeviceService.ConnectAsync(server);

        var tools = await client.ListToolsAsync();
        await ControllerRig.UntilAsync(() => flow.Attempts > 0, "The controller's open of the given flow");

        Assert.That(tools.Select(tool => tool.Name),
            Is.SupersetOf(Enum.GetValues<DeviceTool>().Select(tool => tool.Wire())));
    }

    /// <summary>
    /// The composition fits the lights' driver; with no history folder named, as by default, the camera still starts,
    /// its lights unavailable behind a lockout.
    /// </summary>
    [Test]
    public async Task TheComposition_FitsTheLights_UnavailableWithNoHistoryFolder()
    {
        await using var service = CameraComposition.Compose(CompleteCamera.Arguments([]),
                new FlowReaderTests.ScriptedFlow())
            .WithWebHost(web => web.UseTestServer())
            .Build();
        InMemoryDeviceService.TellAddresses(service, InMemoryDeviceService.LoopbackAddresses);
        await service.StartAsync();

        // The controller's Boot asks every part once the start has qualified them.
        var register = service.Services.GetRequiredService<HealthRegister>();
        var lockedOut =
            new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.ProtectionLockout);
        await ControllerRig.UntilAsync(() => LightsIn(register) == lockedOut, "The lights' first check");

        Assert.That(LightsIn(register), Is.EqualTo(lockedOut));
    }

    /// <summary>The lights' health as the register holds it now.</summary>
    private static PartHealth LightsIn(HealthRegister register) =>
        register.Parts.Single(health => health.Part == DevicePart.InfraredLights);
}
