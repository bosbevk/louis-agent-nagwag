using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Commissioning;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Service.Tests.Control.Lights;

/// <summary>
/// The lights the controller's rig is fitted with: the real lights' driver over the pretend hardware, its history
/// installed in a fake folder and qualified on the rig's clock, ok, or locked out as after a session the program never
/// finished.
/// </summary>
internal sealed class RigLights : IAsyncDisposable
{
    private readonly string _folder;
    private readonly FolderPlatform _platform;
    private readonly TimeProvider _clock;

    /// <summary>Lights whose history folder is installed, no driver made yet.</summary>
    private RigLights(string folder, FolderPlatform platform, TimeProvider clock)
    {
        _folder = folder;
        _platform = platform;
        _clock = clock;
        Driver = NewDriver();
    }

    /// <summary>The pretend hardware behind the driver, which a test holds, fails or asks whether it is lit.</summary>
    public PretendLightsHardware Hardware { get; } = new();

    /// <summary>The lights' real driver, qualified.</summary>
    public InfraredLightsDriver Driver { get; private set; }

    /// <summary>Lights installed and qualified on this clock: ok, or locked out for an interrupted session.</summary>
    public static async Task<RigLights> QualifiedAsync(TimeProvider clock, bool lockedOut)
    {
        var folder = Directory.CreateTempSubdirectory("nagwag-controller-lights-").FullName;
        var platform = new FolderPlatform();
        await CameraCompositionTests.InstallAsync(folder, platform);

        var lights = new RigLights(folder, platform, clock);
        await lights.Driver.QualifyAsync(CancellationToken.None);
        if (!lockedOut)
            return lights;

        // Lit and then let go without its stop, as a program that died would, so the next start is locked out.
        await lights.Driver.TurnOnAsync(CancellationToken.None);
        await lights.Driver.DisposeAsync();
        lights.Driver = lights.NewDriver();
        await lights.Driver.QualifyAsync(CancellationToken.None);
        return lights;
    }

    /// <summary>A person's recommissioning of the lights, which clears a lockout.</summary>
    public async Task RecommissionAsync()
    {
        var answer = await ((IRecommissions)Driver).RecommissionAsync(CancellationToken.None);
        Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Done));
    }

    /// <summary>Stops the lights' loop and lets the folder go.</summary>
    public async ValueTask DisposeAsync()
    {
        await Driver.DisposeAsync();
        _platform.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>A driver over the rig's hardware and history, on the rig's clock.</summary>
    private InfraredLightsDriver NewDriver() =>
        new(Hardware, new HistoryLocation(_folder, _platform.CreateWriter),
            new ProtectionLog(NullLogger<ProtectionLog>.Instance), _clock);
}
