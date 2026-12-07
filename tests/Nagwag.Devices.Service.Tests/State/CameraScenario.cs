using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.State;

/// <summary>
/// A complete camera as its builder makes it, served in memory with the pretend event flow, on a clock that moves only
/// when a test moves it, and with its start held where the service checks its addresses until the test lets it go.
/// </summary>
internal sealed class CameraScenario : IAsyncDisposable
{
    /// <summary>How long a test waits, in real time, for the start to reach its hold or the camera a state.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>How far the clock moves at a time when a test lets time pass: one sample period.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(500);

    private readonly DeviceService _service;

    /// <summary>The service built around the pretend camera, not yet started.</summary>
    public CameraScenario()
    {
        // The clock and the hold are given before the builder registers anything, so the clock is the device's.
        _service = CompleteCamera.Create(Camera)
            .WithWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddSingleton<TimeProvider>(Clock);
                    services.AddSingleton<IHostedService>(Held);
                }))
            .Build();
    }

    /// <summary>The clock the whole device runs on.</summary>
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 7, 21, 0, 0, TimeSpan.Zero));

    /// <summary>The pretend camera the service turns.</summary>
    public PretendCamera Camera { get; } = new();

    /// <summary>The work that holds the service's start before its address check.</summary>
    public HeldStart Held { get; } = new();

    /// <summary>The camera's state, as the service keeps it.</summary>
    public CameraStates States => _service.Services.GetRequiredService<CameraStates>();

    /// <summary>How the camera's module is doing, as the service's register holds it.</summary>
    public PartCondition CameraModule =>
        _service.Services.GetRequiredService<HealthRegister>().Parts
            .Single(health => health.Part == DevicePart.CameraModule).Condition;

    /// <summary>The controller's run, once the service has started it.</summary>
    public Task? Controller =>
        _service.Services.GetServices<IHostedService>().OfType<CameraController>().SingleOrDefault()?.ExecuteTask;

    /// <summary>
    /// Tells the test server it stands for these addresses, starts the service, and waits until its start is held;
    /// answers the start, which goes on once the hold is let go.
    /// </summary>
    public async Task<Task> StartHeldAsync(params string[] addresses)
    {
        InMemoryDeviceService.TellAddresses(_service, addresses);
        var starting = _service.StartAsync();
        await Held.Reached.WaitAsync(Patience);
        return starting;
    }

    /// <summary>Waits, in real time, for the camera to reach this state, without moving the clock.</summary>
    public async Task UntilAsync(OperatingState state)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (States.Current != state)
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"The camera stayed in {States.Current} and never reached {state}.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>Lets this much time pass, a sample period at a time.</summary>
    public async Task PassTimeAsync(TimeSpan time)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += Tick)
        {
            Clock.Advance(Tick);
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>Lets go of a hold still in place, then stops the service.</summary>
    public async ValueTask DisposeAsync()
    {
        Held.Release();
        await _service.DisposeAsync();
    }
}
