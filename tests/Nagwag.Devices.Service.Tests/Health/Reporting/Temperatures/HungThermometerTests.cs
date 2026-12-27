using System.Text.Json;
using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Head;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Health.Reporting.Temperatures;

/// <summary>
/// A thermometer that hangs holds up nothing but the health that asked it, and that for 2 seconds: the whole device
/// goes on noticing its faults, taking its photos and stopping, with the read still out.
/// </summary>
public sealed class HungThermometerTests
{
    /// <summary>How long the health waits for a thermometer.</summary>
    private static readonly TimeSpan ReadDeadline = TimeSpan.FromSeconds(2);

    /// <summary>
    /// A part that breaks while the health waits is written down at once and takes the device to Fault. The health
    /// then comes whole after its 2 seconds, and tells of both.
    /// </summary>
    [Test]
    public async Task APartThatBreaks_StillTakesTheDeviceToFault()
    {
        await using var scenario = new CameraScenario();
        await scenario.StartWatchingAsync();
        var hung = scenario.Thermometer.HangRead();
        try
        {
            var asking = await AskAndHangAsync(scenario, hung);

            // The clock stands still from here on, so nothing but the hung read is waited for.
            var marking = Task.Run(() => scenario.Register.MarkDown(DevicePart.CameraModule, PartReason.NoResponse));
            Assert.That(await EndsAsync(marking), Is.True, "The part's fault was written down.");
            // On a thread of its own, since even asking for the state waits when something holds the camera's states.
            var reaching = Task.Run(() => scenario.UntilAsync(OperatingState.Fault));
            Assert.That(await EndsAsync(reaching), Is.True, "The device came to Fault.");
            await reaching;
            var stillAsking = !asking.IsCompleted;
            var page = await AnswerAtTheDeadlineAsync(scenario, asking);

            Assert.Multiple(() =>
            {
                Assert.That(stillAsking, Is.True, "The health waited for its thermometer.");
                Assert.That(page.GetProperty("state").GetString(), Is.EqualTo("fault"));
                Assert.That(PageWarmth.ReadFrom(page)?.Missing, Is.EqualTo("unreadable"));
            });
        }
        finally
        {
            hung.LetGo();
        }
    }

    /// <summary>A photo asked for while the health waits comes at once, and the health after its 2 seconds.</summary>
    [Test]
    public async Task APhoto_StillComes()
    {
        await using var scenario = new CameraScenario();
        await scenario.StartInDetectionAsync();
        var hung = scenario.Thermometer.HangRead();
        try
        {
            var asking = await AskAndHangAsync(scenario, hung);

            var taking = scenario.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire()).AsTask();
            Assert.That(await EndsAsync(taking), Is.True, "The photo came.");
            var photo = await taking;
            var stillAsking = !asking.IsCompleted;
            var page = await AnswerAtTheDeadlineAsync(scenario, asking);

            Assert.Multiple(() =>
            {
                Assert.That(photo.IsError, Is.Not.True);
                Assert.That(photo.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1));
                Assert.That(stillAsking, Is.True, "The health waited for its thermometer.");
                Assert.That(PageWarmth.ReadFrom(page)?.Missing, Is.EqualTo("unreadable"));
            });
        }
        finally
        {
            hung.LetGo();
        }
    }

    /// <summary>
    /// A device told to stop while a health waits ends its run with no failure and is let go, though the read never
    /// comes back.
    /// </summary>
    [Test]
    public async Task TheStop_WaitsForNoRead()
    {
        var thermometer = new PretendPiThermometer();
        var service = CompleteCamera.Create(new PretendCamera())
            .WithWebHost(web => web.UseTestServer()
                .ConfigureServices(services => services.AddSingleton<IPiThermometer>(thermometer)))
            .Build();
        var server = InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        var hung = thermometer.HangRead();
        try
        {
            var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
            {
                var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(CameraScenario.Patience);
                _ = client.ReadResourceAsync(HealthResource.Address).AsTask();
                await hung.Reached.WaitAsync(CameraScenario.Patience);
            });
            var isLetGo = await EndsAsync(service.DisposeAsync().AsTask());

            Assert.Multiple(() =>
            {
                Assert.That(thrown, Is.Null);
                Assert.That(isLetGo, Is.True, "The device was let go.");
                Assert.That(thermometer.AnsweredReads, Is.Zero, "The read was still out.");
            });
        }
        finally
        {
            hung.LetGo();
        }
    }

    /// <summary>Asks for the health, and comes back once its read hangs.</summary>
    private static async Task<Task<ReadResourceResult>> AskAndHangAsync(CameraScenario scenario, HungCall hung)
    {
        var asking = scenario.Client.ReadResourceAsync(HealthResource.Address).AsTask();
        await hung.Reached.WaitAsync(CameraScenario.Patience);
        return asking;
    }

    /// <summary>The health that was asked for, which must come once the read's 2 seconds are over.</summary>
    private static async Task<JsonElement> AnswerAtTheDeadlineAsync(CameraScenario scenario,
        Task<ReadResourceResult> asking)
    {
        scenario.Clock.Advance(ReadDeadline);
        Assert.That(await EndsAsync(asking), Is.True, "The health came at its thermometer's deadline.");

        return JsonElement.Parse(((TextResourceContents)(await asking).Contents.Single()).Text);
    }

    /// <summary>Whether this ends within a test's patience, in real time.</summary>
    private static async Task<bool> EndsAsync(Task work) =>
        await Task.WhenAny(work, Task.Delay(CameraScenario.Patience)) == work;
}
