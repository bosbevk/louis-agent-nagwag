using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Nagwag.Devices.Contract.Tools;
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
}
