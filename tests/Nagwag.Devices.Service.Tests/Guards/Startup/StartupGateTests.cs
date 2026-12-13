using System.Net;
using System.Reflection;
using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.Fakes;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Guards.Startup;

/// <summary>
/// Nothing the service does is reached before it has checked where it really listens. While its start is held
/// between the server serving and that check, every request is answered 503; once the check passes, the same request
/// is served; and when it fails, the service stays shut.
/// </summary>
public class StartupGateTests
{
    /// <summary>How long a test waits for the start to reach its hold, or to finish once let go.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The angle each test asks for, which a request before the check must never reach.</summary>
    private const int Asked = 20;

    /// <summary>This machine, as a client on it addresses the service.</summary>
    private const string ThisMachine = "127.0.0.1:5100";

    /// <summary>
    /// Only the service opens its gate: a program using it can name neither the gate, its start signal nor the
    /// container they live in, so it can't open them before the check.
    /// </summary>
    [Test]
    public void TheGateTheSignalAndTheContainer_AreNotPartOfThePublicApi()
    {
        var services = typeof(DeviceService).GetProperty(
            nameof(DeviceService.Services), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        Assert.Multiple(() =>
        {
            Assert.That(typeof(StartupGate).IsPublic, Is.False);
            Assert.That(typeof(StartupSignal).IsPublic, Is.False);
            Assert.That(services?.GetMethod?.IsAssembly, Is.True);
        });
    }

    /// <summary>
    /// Before the check, /mcp and every other path are answered 503 with no body, and a pan never reaches the camera.
    /// </summary>
    [Test]
    public async Task BeforeTheCheck_EveryRequestIsAnswered503()
    {
        var camera = new PretendCamera();
        var held = new HeldStart();
        await using var service = HeldService(camera, held);
        var server = InMemoryDeviceService.TellAddresses(service, InMemoryDeviceService.LoopbackAddresses);
        var starting = service.StartAsync();
        await held.Reached.WaitAsync(Patience);

        // The start is let go however the requests end, so a failing request can't leave it held.
        int pan;
        Answer root;
        Answer elsewhere;
        try
        {
            pan = await PanRequest.SendAsync(server, Asked, ThisMachine);
            root = await GetAsync(server, "/");
            elsewhere = await GetAsync(server, "/anything-else");
        }
        finally
        {
            held.Release();
        }

        await starting.WaitAsync(Patience);

        var shut = new Answer(HttpStatusCode.ServiceUnavailable, string.Empty);
        Assert.Multiple(() =>
        {
            Assert.That(pan, Is.EqualTo(StatusCodes.Status503ServiceUnavailable));
            Assert.That(root, Is.EqualTo(shut));
            Assert.That(elsewhere, Is.EqualTo(shut));
            Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>
    /// Once the check passes, the same pan reaches the tool and turns the camera, once the camera is in Detection,
    /// where a caller may pan.
    /// </summary>
    [Test]
    public async Task OnceTheCheckPasses_TheSameRequestIsServed()
    {
        await using var scenario = new CameraScenario();
        var starting = await scenario.StartHeldAsync(InMemoryDeviceService.LoopbackAddresses);

        scenario.Held.Release();
        await starting.WaitAsync(Patience);
        await scenario.UntilAsync(OperatingState.Watching);
        await scenario.WalkToDetectionAsync();
        var pan = await PanRequest.SendAsync(scenario.Server, Asked, ThisMachine);

        Assert.Multiple(() =>
        {
            Assert.That(pan, Is.EqualTo(StatusCodes.Status200OK));
            Assert.That(scenario.Camera.Aim, Is.EqualTo(new AimAngles(Asked, 0)));
        });
    }

    /// <summary>
    /// When the check finds an address that isn't loopback, the service is refused as before, a request sent while
    /// it was held got 503, and one sent after the refusal is still answered 503.
    /// </summary>
    [Test]
    public async Task WhenTheCheckFails_TheServiceStaysShut()
    {
        var camera = new PretendCamera();
        var held = new HeldStart();
        await using var service = HeldService(camera, held);
        string[] addresses = [.. InMemoryDeviceService.LoopbackAddresses, "http://127.0.0.2:5100"];
        var server = InMemoryDeviceService.TellAddresses(service, addresses);
        var notLoopback = new AddressNotLoopbackHoles("http://127.0.0.2:5100");
        var starting = service.StartAsync();
        await held.Reached.WaitAsync(Patience);

        int whileHeld;
        try
        {
            whileHeld = await PanRequest.SendAsync(server, Asked, ThisMachine);
        }
        finally
        {
            held.Release();
        }

        var refused = await CaughtAsync(starting.WaitAsync(Patience));
        var afterRefusal = await PanRequest.SendAsync(server, Asked, ThisMachine);

        Assert.Multiple(() =>
        {
            Assert.That(refused?.Message,
                Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.AddressNotLoopback, notLoopback)));
            Assert.That(whileHeld, Is.EqualTo(StatusCodes.Status503ServiceUnavailable));
            Assert.That(afterRefusal, Is.EqualTo(StatusCodes.Status503ServiceUnavailable));
            Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>The service in memory for this camera, with this work holding its start.</summary>
    private static DeviceService HeldService(PretendCamera camera, HeldStart held) =>
        CompleteCamera.Create(camera)
            .WithWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services => services.AddSingleton<IHostedService>(held)))
            .Build();

    /// <summary>What a GET of this path is answered, from a client on this machine.</summary>
    private static async Task<Answer> GetAsync(TestServer server, string path)
    {
        using var client = server.CreateClient();
        using var answered = await client.GetAsync(path);
        return new Answer(answered.StatusCode, await answered.Content.ReadAsStringAsync());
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

    /// <summary>A request's answer: its status and its body.</summary>
    private sealed record Answer(HttpStatusCode Status, string Body);
}
