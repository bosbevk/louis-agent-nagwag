using LouisAgent.Core.Mcp.Listing;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

/// <summary>
/// The device service running for real on its own port, put together as its program puts it together, with pretend
/// parts a test can watch and move.
/// </summary>
internal sealed class PretendEye : IAsyncDisposable
{
    /// <summary>How long the Eye may take to do what a test waits for.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Its area, and a sweep that rests far longer than any test, so every order its head gets is a caller's.
    /// </summary>
    private static readonly string[] Settings = ["--Device:Area=front-yard", "--Controller:SweepDwell=01:00:00"];

    private readonly PretendPresenceSensor _presence = new();
    private readonly PretendEventFlow _flow = new();
    private readonly DeviceHost _service;

    /// <summary>An Eye put together and not started yet.</summary>
    private PretendEye() =>
        // The part fitted last wins, so these take the place of the composition's own.
        _service = CameraComposition.Compose(Settings, _flow)
            .WithCamera(Camera)
            .WithPresenceSensor(_presence)
            .WithSpeaker(Speaker)
            .WithInfraredLights(_ => Lights)
            .Build();

    /// <summary>Its camera.</summary>
    public CountedCamera Camera { get; } = new();

    /// <summary>Its speaker, which keeps all it was asked to say.</summary>
    public PretendSpeaker Speaker { get; } = new();

    /// <summary>Its lights.</summary>
    public CountedLights Lights { get; } = new();

    /// <summary>
    /// Starts an Eye and waits until it watches with every part checked. It fails when the port is taken, rather than
    /// let a test talk to somebody else's Eye.
    /// </summary>
    public static async Task<PretendEye> StartAsync()
    {
        var eye = new PretendEye();
        try
        {
            await eye._service.StartAsync();
        }
        catch (IOException taken)
        {
            await eye.DisposeAsync();
            Assert.Fail($"Port 5100 is taken: close your service or tunnel. {taken.Message}");
        }

        await UntilAsync(eye.IsWatchingWithEveryPartChecked, "The Eye's first health check, with its lights put out,");
        return eye;
    }

    /// <summary>The hash a person would accept for these of its tools, worked out from what it lists now.</summary>
    public static async Task<string> HashOfAsync(Uri address, IReadOnlyCollection<string> tools)
    {
        var http = new HttpClientTransportOptions { Endpoint = address };
        await using var client = await McpClient.CreateAsync(new HttpClientTransport(http));

        var listed = await client.ListToolsAsync();
        return ServerToolsHash.Of(listed.Select(tool => tool.ProtocolTool), tools).Value;
    }

    /// <summary>Has the radar see someone, and waits until the camera has noticed.</summary>
    public async Task NoticeSomeoneAsync()
    {
        // The radar alone, so the camera stays in Detection, where it holds its head still.
        _presence.Sense(new PresenceReading(new RadarReading(true, 4), new HeatReading(false)));

        await UntilAsync(() => State == OperatingState.Detection, "The camera's notice of someone");
    }

    /// <summary>Has the event flow ask for an alert, a state the Eye may speak in, and waits until it is on.</summary>
    public async Task RaiseAlertAsync()
    {
        var alert = new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request);
        _flow.Send(alert);

        await UntilAsync(() => State == OperatingState.Alert, "The alert");
    }

    /// <summary>Stops the Eye and lets its port go, as a pulled plug would.</summary>
    public ValueTask DisposeAsync() => _service.DisposeAsync();

    /// <summary>The state the camera is in now.</summary>
    private OperatingState State => _service.Services.GetRequiredService<CameraStates>().Current;

    /// <summary>
    /// Whether the camera watches, every part has had its first check, and the lights had their own order to go out.
    /// </summary>
    private bool IsWatchingWithEveryPartChecked()
    {
        var parts = _service.Services.GetRequiredService<HealthRegister>().Parts;
        return State == OperatingState.Watching && Lights.Orders > 0 &&
               parts.All(part => part.Reason != PartReason.NotCheckedYet);
    }

    /// <summary>Waits until this holds, and fails naming it when it never does.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"{what} never came in {Patience}.");
            await Task.Delay(TimeSpan.FromMilliseconds(10), CancellationToken.None);
        }
    }
}
