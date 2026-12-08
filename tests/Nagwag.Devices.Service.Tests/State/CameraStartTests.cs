using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Tests.Hosting;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.State;

/// <summary>
/// The camera, as its builder puts it together, starts its states only once the service has checked where it
/// listens: nothing is checked or moved while that check is held, Boot runs once it passes, nothing happens when it
/// fails, and the controller ends cleanly when the service stops before the check.
/// </summary>
public class CameraStartTests
{
    /// <summary>An address that isn't loopback, which the service's check refuses.</summary>
    private const string NotLoopback = "http://127.0.0.2:5100";

    private CameraScenario _scenario = null!;

    /// <summary>A complete camera around the pretend parts, not yet started.</summary>
    [SetUp]
    public void SetUp() => _scenario = new CameraScenario();

    /// <summary>Stops the camera and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _scenario.DisposeAsync();

    /// <summary>While the address check is held, the camera stays in Boot and no part is checked.</summary>
    [Test]
    public async Task WhileTheCheckIsHeld_NothingIsChecked()
    {
        await _scenario.StartHeldAsync(InMemoryDeviceService.LoopbackAddresses);

        await _scenario.PassTimeAsync(TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(_scenario.States.Current, Is.EqualTo(Boot));
            Assert.That(_scenario.CameraModule, Is.EqualTo(PartCondition.Unavailable));
        });
    }

    /// <summary>Once the check passes, Boot's check finds every part ok, and the camera watches.</summary>
    [Test]
    public async Task OnceTheCheckPasses_BootsCheck_BringsWatching()
    {
        var starting = await _scenario.StartHeldAsync(InMemoryDeviceService.LoopbackAddresses);

        _scenario.Held.Release();
        await starting.WaitAsync(CameraScenario.Patience);
        await _scenario.UntilAsync(Watching);

        Assert.That(_scenario.CameraModule, Is.EqualTo(PartCondition.Ok));
    }

    /// <summary>
    /// When the check refuses an address, the camera stays in Boot, no part is checked and nothing moves.
    /// </summary>
    [Test]
    public async Task WhenTheCheckFails_NothingIsCheckedOrMoved()
    {
        await RefusedAsync();

        await _scenario.PassTimeAsync(TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(_scenario.States.Current, Is.EqualTo(Boot));
            Assert.That(_scenario.CameraModule, Is.EqualTo(PartCondition.Unavailable));
            Assert.That(_scenario.Camera.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>The service a failed check stops ends the controller's wait cleanly, with nothing thrown.</summary>
    [Test]
    public async Task StoppedBeforeTheCheck_TheControllerEndsCleanly()
    {
        await RefusedAsync();

        Assert.That(_scenario.Controller?.Status, Is.EqualTo(TaskStatus.RanToCompletion));
    }

    /// <summary>
    /// Starts the service on an address that isn't loopback, lets the check run, and waits for its refusal.
    /// </summary>
    private async Task RefusedAsync()
    {
        string[] addresses = [.. InMemoryDeviceService.LoopbackAddresses, NotLoopback];
        var starting = await _scenario.StartHeldAsync(addresses);

        _scenario.Held.Release();

        Assert.That(async () => await starting.WaitAsync(CameraScenario.Patience),
            Throws.InvalidOperationException);
    }
}
