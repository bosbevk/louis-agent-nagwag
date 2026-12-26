using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Gate.Fakes;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Gate.Actions;

/// <summary>
/// The whole service says how the bench's picture switch stands, in the start's log and at nagwag://health. Both say
/// what the gate goes by, never what the setting asks for, and the log says nothing of a switch that is simply off.
/// </summary>
public class PictureSwitchSaidTests
{
    private static readonly TimeSpan Patience = CameraScenario.Patience;

    /// <summary>What the start warns of each way the switch can stand, nothing for one that is simply off.</summary>
    private static readonly Dictionary<SwitchState, DeviceServiceStartMessage?> Warnings = new()
    {
        [SwitchState.Off] = null,
        [SwitchState.On] = DeviceServiceStartMessage.PicturesInWatchingOn,
        [SwitchState.OffWithAMotor] = DeviceServiceStartMessage.PicturesInWatchingWithAMotor,
        [SwitchState.OffBesideThisFlow] = DeviceServiceStartMessage.PicturesInWatchingBesideThisFlow,
        [SwitchState.OffUnreadable] = DeviceServiceStartMessage.PicturesInWatchingUnreadable
    };

    /// <summary>
    /// The gate, the health and the start's log agree: on only where the gate lets a picture in, and turned on beside a
    /// flow that isn't the pretend one, or with a value in place of the whole section, all of them say it is off. The
    /// start has ended by the time its log is read.
    /// </summary>
    [TestCase("--Bench:PicturesInWatching=False", true, SwitchState.Off)]
    [TestCase("--Bench:PicturesInWatching=True", true, SwitchState.On)]
    [TestCase("--Bench:PicturesInWatching=True", false, SwitchState.OffBesideThisFlow)]
    [TestCase("--Bench:PicturesInWatching=yes", true, SwitchState.OffUnreadable)]
    [TestCase("--Bench=True", true, SwitchState.OffUnreadable)]
    public async Task WhatIsSaid_IsWhatHolds(string setting, bool besideThePretendFlow, SwitchState holds)
    {
        using var logs = new RecordingLogs();
        IEventFlow flow = besideThePretendFlow ? new PretendEventFlow() : new OpenFlow();
        var builder = CompleteCamera
            .Create(new PretendCamera(), new PretendPresenceSensor(), new PretendThermalSensor(), new PretendSpeaker(),
                flow, setting)
            .WithWebHost(web => web.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(logs)));
        await using var service = CompositionTests.Built(builder, out var server);

        await service.StartAsync().WaitAsync(Patience);
        var onThePage = await ReadSwitchAsync(server);

        var permissions = service.Services.GetRequiredService<CallPermissions>();
        string[] expected = Warnings[holds] is { } warning ? [$"Warning: {MessageText.Template(warning)}"] : [];
        Assert.Multiple(() =>
        {
            Assert.That(onThePage, Is.EqualTo(holds.Wire()));
            Assert.That(LinesOfTheHost(logs), Is.EqualTo(expected));
            Assert.That(permissions.Allows(OperatingState.Watching, DeviceAction.CameraCaptureFrame),
                Is.EqualTo(holds == SwitchState.On));
        });
    }

    /// <summary>
    /// Each way the switch can stand has its own warning, a real motor's among them, which the test above can't fit.
    /// </summary>
    [Test]
    public void EachWayItStands_HasItsOwnWarning_AndOffHasNone([Values] SwitchState pictures) =>
        Assert.That(DeviceHost.WarningOf(pictures), Is.EqualTo(Warnings[pictures]));

    /// <summary>What the health at nagwag://health says of the switch, or nothing when it has no word on it.</summary>
    private static async Task<string?> ReadSwitchAsync(TestServer server)
    {
        await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
        var read = await client.ReadResourceAsync(HealthResource.Address).AsTask().WaitAsync(Patience);
        var health = JsonElement.Parse(((TextResourceContents)read.Contents.Single()).Text);
        return health.TryGetProperty("picturesInWatching", out var pictures) ? pictures.GetString() : null;
    }

    /// <summary>Every line the host itself logged, each with its level.</summary>
    private static string[] LinesOfTheHost(RecordingLogs logs) =>
    [
        .. logs.Entries.Where(entry => entry.Category == typeof(DeviceHost).FullName)
            .Select(entry => $"{entry.Level}: {entry.Text}")
    ];
}
