using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Service.Tests.Hosting.Qualification.LeftOut;

/// <summary>
/// Lights the start goes on without, over their real driver and pretend hardware: each time their output sticks on
/// afterwards, and it gives no light, since the start held them dark as it left them out.
/// </summary>
public sealed class LeftOutLightsTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>How long a test waits, in real time, for what happens off its own thread.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private string _folder = null!;
    private FolderPlatform _platform = null!;
    private PretendLightsHardware _hardware = null!;
    private InfraredLightsDriver _driver = null!;
    private FakeTimeProvider _startsClock = null!;
    private HealthRegister _register = null!;
    private StartupQualification _qualification = null!;

    /// <summary>The start of a device with lights alone, whose history was installed.</summary>
    [SetUp]
    public async Task BuildTheStartAsync()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-left-out-lights-").FullName;
        _platform = new FolderPlatform();
        await CameraCompositionTests.InstallAsync(_folder, _platform);

        // The lights have a clock of their own that never moves, or their own deadline would end a held read before the
        // start's does, and their watch would see the output stuck on.
        _hardware = new PretendLightsHardware();
        var history = new HistoryLocation(_folder, _platform.CreateWriter);
        var journal = new ProtectionLog(NullLogger<ProtectionLog>.Instance);
        _driver = new InfraredLightsDriver(_hardware, history, journal, new FakeTimeProvider());

        _startsClock = new FakeTimeProvider();
        var lights = new HealthRegister.Source(_driver, [DevicePart.InfraredLights]);
        _register = new HealthRegister(DeviceProfile.Camera, [lights], NullLogger<HealthRegister>.Instance);
        var overdue = new OverdueCalls(_startsClock, NullLogger<OverdueCalls>.Instance);
        var calls = new PartCalls(_register, overdue, camera: null);
        var options = Options.Create(new QualificationOptions { Deadline = Deadline });
        _qualification = new StartupQualification([new QualifyingDriver(_driver, [DevicePart.InfraredLights])], calls,
            _register, new LightsInhibit(_driver, calls, _startsClock), options, _startsClock,
            NullLogger<StartupQualification>.Instance);
    }

    /// <summary>The driver goes first, then its history.</summary>
    [TearDown]
    public async Task RemoveTheFolderAsync()
    {
        await _driver.DisposeAsync();
        _platform.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// A proof that ends well just past its deadline has its watch running, and the lights are left out all the same.
    /// </summary>
    [Test]
    public async Task LightsProvedJustTooLate_AreHeldDark()
    {
        var read = _hardware.Hold(LightsCall.Read);
        var looks = new HeldLooks();
        var running = looks.Begin(() => _qualification.RunAsync(CancellationToken.None));
        await read.Reached.WaitAsync(Patience);
        _startsClock.Advance(Deadline);
        await ControllerRig.UntilAsync(() => looks.Held == 1, "The start's look at the missed deadline");

        read.Release();
        await ControllerRig.UntilAsync(() => _driver.IsQualified, "The late proof");
        looks.LetGo();
        await running.WaitAsync(Patience);
        await _qualification.AbandonedEndedAsync().WaitAsync(Patience);

        Assert.That(_qualification.HasQualified(_driver), Is.True, "their watch runs, and their stop is owed");
        await AssertHeldDarkAsync(PartReason.DriverTimedOut);
    }

    /// <summary>A first reading that fails names its own part, and the lights then have no watch at all.</summary>
    [Test]
    public async Task LightsWhoseFirstReadingFails_AreHeldDark()
    {
        _hardware.Fail(LightsCall.Read);

        await _qualification.RunAsync(CancellationToken.None).WaitAsync(Patience);

        await AssertHeldDarkAsync(PartReason.NoResponse);
    }

    /// <summary>
    /// Sticks the output on, and fails unless it gives no light, inhibited, with the lights still down for this reason
    /// after a health check.
    /// </summary>
    private async Task AssertHeldDarkAsync(PartReason reason)
    {
        _hardware.StickOn();
        await _register.RefreshAsync(CancellationToken.None);

        var held = new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable, reason);
        Assert.Multiple(() =>
        {
            Assert.That((_hardware.IsLit, _hardware.IsInhibited), Is.EqualTo((false, true)));
            Assert.That(_register.Parts.Single(health => health.Part == DevicePart.InfraredLights), Is.EqualTo(held));
        });
    }
}
