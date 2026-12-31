using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Commissioning;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Control.Lights;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Events;
using Nagwag.Storage.Testing;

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
        var server = InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        await service.StartAsync();
        await using var client = await InMemoryDeviceHost.ConnectAsync(server);

        var tools = await client.ListToolsAsync();
        await ControllerRig.UntilAsync(() => flow.Attempts > 0, "The controller's open of the given flow");

        // As shipped it serves every tool but the watch's, which needs a setting that is off.
        var shipped = Enum.GetValues<DeviceTool>().Where(tool => tool is not DeviceTool.CameraWatch);
        Assert.That(tools.Select(tool => tool.Name), Is.EquivalentTo(shipped.Select(tool => tool.Wire())));
    }

    /// <summary>
    /// The composition fits the lights' driver; with no history folder named, as by default, the camera still starts
    /// and watches, its lights unavailable behind a lockout and never a reason for Fault.
    /// </summary>
    [Test]
    public async Task TheComposition_FitsTheLights_UnavailableWithNoHistoryFolder()
    {
        await using var service = CameraComposition.Compose(CompleteCamera.Arguments([]), new PretendEventFlow())
            .WithWebHost(web => web.UseTestServer())
            .Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        await service.StartAsync();

        // The controller's Boot asks every part once the start has qualified them, and goes on to watch.
        var states = service.Services.GetRequiredService<CameraStates>();
        await ControllerRig.UntilAsync(() => states.Current == OperatingState.Watching, "The camera's watch");
        var register = service.Services.GetRequiredService<HealthRegister>();

        Assert.That(LightsIn(register),
            Is.EqualTo(new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable,
                PartReason.ProtectionLockout)));
    }

    /// <summary>
    /// The camera composed as the program composes it, its lights' history made by installation: the lights qualify
    /// and answer ok, and the pretend hardware is never lit through the start, a refresh and the stop, which leaves
    /// them inhibited.
    /// </summary>
    [Test]
    public async Task TheComposedCamera_WithAnInstalledHistory_QualifiesItsLights_AndNeverLightsThem()
    {
        var folder = Directory.CreateTempSubdirectory("nagwag-camera-lights-").FullName;
        using var platform = new FolderPlatform();
        try
        {
            await InstallAsync(folder, platform);

            // The composition's own lights, over hardware the test can watch.
            var hardware = new PretendLightsHardware();
            await using var service = CameraComposition.Compose(
                    CompleteCamera.Arguments([$"--Lights:HistoryFolder={folder}"]), new PretendEventFlow(), hardware)
                .WithHistoryWriter(platform.CreateWriter)
                .WithWebHost(web => web.UseTestServer())
                .Build();
            InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
            var register = service.Services.GetRequiredService<HealthRegister>();
            var lit = new List<bool>();

            var running = service.RunAsync();
            var ok = new PartHealth(DevicePart.InfraredLights, PartCondition.Ok, null);
            await ControllerRig.UntilAsync(() => LightsIn(register) == ok, "The lights' first check");
            lit.Add(hardware.IsLit);
            await register.RefreshAsync(CancellationToken.None);
            lit.Add(hardware.IsLit);
            service.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
            await running.WaitAsync(TimeSpan.FromSeconds(10));
            lit.Add(hardware.IsLit);

            Assert.Multiple(() =>
            {
                Assert.That(lit, Is.All.False);
                Assert.That(hardware.IsInhibited, Is.True);
            });
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// A camera with no lights builds and starts in Development, where the container checks every registration as
    /// it is built.
    /// </summary>
    [Test]
    public async Task ACameraWithNoLights_BuildsAndStartsInDevelopment()
    {
        await using var service = CompleteCamera.Create(new PretendCamera(), DevelopmentArgument)
            .WithWebHost(web => web.UseTestServer())
            .Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);

        await service.StartAsync();

        Assert.Multiple(() =>
        {
            Assert.That(service.Services.GetRequiredService<IHostEnvironment>().EnvironmentName,
                Is.EqualTo(Environments.Development));
            Assert.That(service.Services.GetService<IInfraredLights>(), Is.Null);
        });
    }

    /// <summary>
    /// A camera with lights builds and starts in Development, every registration the lights bring checked as the
    /// container is built.
    /// </summary>
    [Test]
    public async Task ACameraWithLights_BuildsAndStartsInDevelopment()
    {
        var folder = Directory.CreateTempSubdirectory("nagwag-camera-lights-").FullName;
        using var platform = new FolderPlatform();
        try
        {
            await InstallAsync(folder, platform);
            await using var service = CameraComposition.Compose(
                    CompleteCamera.Arguments([DevelopmentArgument, $"--Lights:HistoryFolder={folder}"]),
                    new PretendEventFlow(), new PretendLightsHardware())
                .WithHistoryWriter(platform.CreateWriter)
                .WithWebHost(web => web.UseTestServer())
                .Build();
            InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);

            await service.StartAsync();

            Assert.Multiple(() =>
            {
                Assert.That(service.Services.GetRequiredService<IHostEnvironment>().EnvironmentName,
                    Is.EqualTo(Environments.Development));
                Assert.That(service.Services.GetService<ControllerLights>(), Is.Not.Null);
            });
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>The argument that runs a service in the Development environment.</summary>
    private const string DevelopmentArgument = "--environment=Development";

    /// <summary>Installs a history in the empty folder, the one way a history is made, as a person would.</summary>
    internal static async Task InstallAsync(string folder, FolderPlatform platform)
    {
        var history = new HistoryLocation(folder, platform.CreateWriter);
        var installer = new InfraredLightsDriver(new PretendLightsHardware(), history,
            new ProtectionLog(NullLogger<ProtectionLog>.Instance), TimeProvider.System);

        var answer = await ((IRecommissions)installer).RecommissionAsync(CancellationToken.None);

        Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Done));
    }

    /// <summary>The lights' health as the register holds it now.</summary>
    private static PartHealth LightsIn(HealthRegister register) =>
        register.Parts.Single(health => health.Part == DevicePart.InfraredLights);
}
