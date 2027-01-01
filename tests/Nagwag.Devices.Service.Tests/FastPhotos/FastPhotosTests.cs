using System.Text.Json;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Kept.Reading;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.FastPhotos;

/// <summary>
/// The whole service with fast photos on: a program asks for a watch, the Eye opens its camera when its sensors notice
/// somebody, and closes it as soon as any of its rules says so.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class FastPhotosTests
{
    /// <summary>
    /// Asked for, a watch opens the camera once and its photos can be read with their strip and their movement, half a
    /// second apart. Once nobody asks any more, as in quiet mode or after a no to photos, it closes within ten seconds.
    /// </summary>
    [Test]
    public async Task AWatch_HasPhotos_UntilNobodyAsksAnyMore()
    {
        await using var scenario = CameraScenario.WithFastPhotos();
        await StartAsync(scenario);
        await OpenAsync(scenario);
        await scenario.PassTimeAsync(TimeSpan.FromSeconds(1));
        KeptGroupReply facts = null!;
        await UntilAsync(async () => (facts = await ReadAsync(scenario)).Pictures.Count >= 2, "two photos");
        var closedWhileAsked = Camera(scenario).Closings;

        await scenario.PassTimeAsync(TimeSpan.FromSeconds(10));
        await ControllerRig.UntilAsync(() => Camera(scenario).Closings == 1, "the closing");

        Assert.Multiple(() =>
        {
            Assert.That(closedWhileAsked, Is.Zero);
            Assert.That(facts.Pictures.Select(one => one.Movement), Is.All.EqualTo(1));
            Assert.That(facts.Pictures[1].TakenAtUtc - facts.Pictures[0].TakenAtUtc,
                Is.EqualTo(TimeSpan.FromSeconds(0.5)));
            Assert.That(Camera(scenario).Openings, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// One sensor that goes on saying yes holds the camera for one minute and no longer. After that, while the camera
    /// rests, a single photo is taken as on any other day.
    /// </summary>
    [Test]
    public async Task AfterOneSensorsMinute_SinglePhotosGoOn()
    {
        // With this switch no state refuses a photo, so only the sensors decide.
        await using var scenario = CameraScenario.WithFastPhotos("--Bench:PicturesInWatching=True");
        await StartAsync(scenario);
        await OpenAsync(scenario);

        for (var seconds = 0; seconds < 64; seconds += 4)
        {
            await AskAsync(scenario);
            await scenario.PassTimeAsync(TimeSpan.FromSeconds(4));
        }

        await ControllerRig.UntilAsync(() => Camera(scenario).Closings == 1, "the closing");
        var said = await AskAsync(scenario);
        var single = await scenario.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire());

        Assert.Multiple(() =>
        {
            Assert.That((said.State, said.Reason),
                Is.EqualTo((WatchState.NotAllowed, (WatchReason?)WatchReason.OneSensorAlone)));
            Assert.That(Camera(scenario).Openings, Is.EqualTo(1));
            Assert.That(single.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Somebody the heat sensor alone notices keeps moving for longer than a minute. Its rests are over before the next
    /// sample, so it says yes all the time, and the camera stays open all the same.
    /// </summary>
    [Test]
    public async Task SomebodyWhoKeepsMoving_KeepsTheCameraOpen_ByOneSensorAlone()
    {
        await using var scenario = CameraScenario.WithFastPhotos("--Bench:PicturesInWatching=True");
        await scenario.StartWatchingAsync();
        await scenario.PassTimeAsync(TimeSpan.FromSeconds(1));
        FeelSomebodyMove(scenario);
        await OpenAsync(scenario);

        for (var seconds = 0; seconds < 120; seconds += 4)
        {
            FeelSomebodyMove(scenario);
            await AskAsync(scenario);
            await scenario.PassTimeAsync(TimeSpan.FromSeconds(4));
        }

        var said = await AskAsync(scenario);
        Assert.That((said.State, Camera(scenario).Closings), Is.EqualTo((WatchState.Open, 0)));
    }

    /// <summary>Each new movement the heat sensor counts is one line in the log, and a long yes adds none.</summary>
    [Test]
    public async Task EachMovementCounted_IsOneLineInTheLog()
    {
        var logs = new RecordingLogs();
        await using var scenario = CameraScenario.WithFastPhotos(logs);
        await scenario.StartWatchingAsync();
        await scenario.PassTimeAsync(TimeSpan.FromSeconds(1));

        for (var moves = 0; moves < 2; moves++)
        {
            FeelSomebodyMove(scenario);
            await scenario.PassTimeAsync(TimeSpan.FromSeconds(3));
        }

        Assert.That(logs.Entries.Select(entry => entry.Text).Where(text => text.Contains("counted a new movement")),
            Is.EqualTo(new[]
            {
                "The heat sensor counted a new movement, number 1 since it was started.",
                "The heat sensor counted a new movement, number 2 since it was started."
            }));
    }

    /// <summary>
    /// The Eye goes to a state that allows no photos, by the same switch that forbids single ones. The camera closes
    /// at once, with no clock moving, and the watch says why.
    /// </summary>
    [Test]
    public async Task AStateThatAllowsNoPhotos_ClosesTheCameraAtOnce()
    {
        await using var scenario = CameraScenario.WithFastPhotos();
        await StartAsync(scenario);
        await OpenAsync(scenario);

        scenario.States.TryChange(StateInput.RequiredLost(afterFirstCheck: true), out _);
        scenario.States.TryChange(StateInput.FaultCleared(), out _);

        Assert.That(scenario.States.Current, Is.EqualTo(OperatingState.Boot));
        await ControllerRig.UntilAsync(() => Camera(scenario).Closings == 1, "the closing");
    }

    /// <summary>A warm camera is never opened, and the watch has single photos of it instead.</summary>
    [Test]
    public async Task ASlowedCamera_IsNotOpened_AndGivesSinglePhotos()
    {
        await using var scenario = CameraScenario.WithFastPhotos("--Bench:PicturesInWatching=True");
        await StartAsync(scenario);
        Camera(scenario).Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Degraded, PartReason.Overheated));
        await ControllerRig.UntilAsync(() =>
        {
            scenario.Clock.Advance(TimeSpan.FromSeconds(0.5));
            return scenario.CameraModule is PartCondition.Degraded;
        }, "the camera's word that it is warm");
        Notice(scenario);

        await UntilAsync(async () =>
        {
            await AskAsync(scenario);
            await scenario.PassTimeAsync(TimeSpan.FromSeconds(0.5));
            return (await ReadAsync(scenario)).Pictures.Count > 0;
        }, "a single photo");

        Assert.That((await AskAsync(scenario)).State, Is.EqualTo(WatchState.Slowed));
        Assert.That(Camera(scenario).Openings, Is.Zero);
    }

    /// <summary>A service that stops leaves no camera open.</summary>
    [Test]
    public async Task AServiceThatStops_LetsTheCameraGo()
    {
        var scenario = CameraScenario.WithFastPhotos();
        await StartAsync(scenario);
        await OpenAsync(scenario);

        await scenario.DisposeAsync();

        await ControllerRig.UntilAsync(() => Camera(scenario).Closings == 1, "the closing");
    }

    /// <summary>The camera of this scenario.</summary>
    private static PretendCamera Camera(CameraScenario scenario) => (PretendCamera)scenario.Camera;

    /// <summary>Starts the service, and has the radar see somebody once the sensors were read quiet.</summary>
    private static async Task StartAsync(CameraScenario scenario)
    {
        await scenario.StartWatchingAsync();
        await scenario.PassTimeAsync(TimeSpan.FromSeconds(1));
        await scenario.WalkToDetectionAsync();
    }

    /// <summary>The radar sees somebody.</summary>
    private static void Notice(CameraScenario scenario) =>
        scenario.Presence.Sense(new PresenceReading(new RadarReading(true, 4), new HeatReading(false)));

    /// <summary>The heat sensor rests and feels somebody again between two reads, and the radar sees nobody.</summary>
    private static void FeelSomebodyMove(CameraScenario scenario)
    {
        scenario.Presence.Sense(new PresenceReading(new RadarReading(false, 0), new HeatReading(false)));
        scenario.Presence.Sense(new PresenceReading(new RadarReading(false, 0), new HeatReading(true)));
    }

    /// <summary>Asks for the watch and lets time pass until it is open.</summary>
    private static Task OpenAsync(CameraScenario scenario) =>
        UntilAsync(async () =>
        {
            var said = await AskAsync(scenario);
            if (said.State is WatchState.Open && Camera(scenario).Openings == 1) return true;

            await scenario.PassTimeAsync(TimeSpan.FromSeconds(0.5));
            return false;
        }, "the open camera");

    /// <summary>Asks for the watch over MCP, and gives what it says.</summary>
    private static async Task<WatchReply> AskAsync(CameraScenario scenario)
    {
        var answer = await scenario.Client.CallToolAsync(DeviceTool.CameraWatch.Wire());
        return answer.StructuredContent!.Value.Deserialize<WatchReply>(WatchWire.Options)!;
    }

    /// <summary>The facts of every photo there is from the first on, at most one read's.</summary>
    private static async Task<KeptGroupReply> ReadAsync(CameraScenario scenario)
    {
        var templates = await scenario.Client.ListResourceTemplatesAsync();
        var watch = templates.Single(one => one.Name == DeviceResource.CameraWatchPhotos.Wire());
        var read = await scenario.Client.ReadResourceAsync(watch.UriTemplate.Split('{')[0]);
        return JsonSerializer.Deserialize<KeptGroupReply>(((TextResourceContents)read.Contents[0]).Text,
            WatchWire.Options)!;
    }

    /// <summary>Tries until this holds, and fails with these words when it never does.</summary>
    private static async Task UntilAsync(Func<Task<bool>> holds, string what)
    {
        using var patience = new CancellationTokenSource(CameraScenario.Patience);
        while (!await holds())
        {
            if (patience.IsCancellationRequested) Assert.Fail($"{what} never came.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }
}
