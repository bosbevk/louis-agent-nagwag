using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Commissioning;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;

/// <summary>
/// The lights' driver on a bench: the pretend hardware, a history folder on the durable write's fake, a fake clock
/// and a journal that keeps every note. A new driver over the same folder stands for the program started again.
/// </summary>
public sealed class LightsBench : IDisposable
{
    /// <summary>How long a test waits for something the driver does on its own.</summary>
    public static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    private readonly List<InfraredLightsDriver> _drivers = [];
    private HeldCall? _pending;

    /// <summary>A bench with a fresh, empty history folder.</summary>
    public LightsBench()
    {
        Folder = Path.Combine(Path.GetTempPath(), $"nagwag-lights-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Folder);
    }

    /// <summary>The folder the history lives in.</summary>
    public string Folder { get; }

    /// <summary>The durable write's fake, which a test can fail at any call.</summary>
    public FolderPlatform Platform { get; } = new();

    /// <summary>The pretend lights.</summary>
    public PretendLightsHardware Hardware { get; } = new();

    /// <summary>The clock every driver on the bench reads.</summary>
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 9, 22, 0, 0, TimeSpan.Zero));

    /// <summary>The notes every driver on the bench sends.</summary>
    public RecordingJournal Journal { get; } = new();

    /// <summary>The history's full path.</summary>
    public string HistoryPath => Path.Combine(Folder, HistoryStore.HistoryName);

    /// <summary>The commit record's full path.</summary>
    public string CommitPath => Path.Combine(Folder, HistoryStore.CommitName);

    /// <summary>A driver over the bench's hardware and folder, as the program would make one at its start.</summary>
    public InfraredLightsDriver NewDriver() => NewDriver(Hardware);

    /// <summary>A driver over this port, often the bench's hardware behind a port a test can break.</summary>
    public InfraredLightsDriver NewDriver(ILightsHardware port)
    {
        var location = new HistoryLocation(Folder, Platform.CreateWriter);
        var driver = new InfraredLightsDriver(port, location, Journal, Time);
        _drivers.Add(driver);
        return driver;
    }

    /// <summary>A history made the one way there is, by installation, then a new driver qualified over it.</summary>
    public async Task<InfraredLightsDriver> InstalledAndQualifiedAsync()
    {
        await InstallAsync();
        var driver = NewDriver();
        await driver.QualifyAsync(CancellationToken.None);
        return driver;
    }

    /// <summary>Installs a history in the bench's empty folder.</summary>
    public async Task InstallAsync()
    {
        var installer = NewDriver();
        var answer = await ((IRecommissions)installer).RecommissionAsync(CancellationToken.None);
        Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Done));
        await installer.DisposeAsync();
    }

    /// <summary>Moves the clock on by whole sampling periods, one at a time, so each timer fires at its tick.</summary>
    public void Tick(int periods = 1)
    {
        for (var period = 0; period < periods; period++)
            Time.Advance(Hardware.Limits.SamplingPeriod);
    }

    /// <summary>
    /// Runs whole passes of the loop, each reading the hardware as the test has set it now. The pass after the last is
    /// left held at its read, which proves the last one finished; <see cref="Settle"/> lets it go.
    /// </summary>
    public async Task PassAsync(int passes = 1)
    {
        _pending ??= await HeldPassAsync();
        for (var pass = 0; pass < passes; pass++)
        {
            var reading = _pending;
            _pending = Hardware.Hold(LightsCall.Read);
            reading.Release();
            Tick();
            await _pending.Reached.WaitAsync(Wait);
        }
    }

    /// <summary>
    /// Lets the held pass read and finish, before the test asks for the driver's turn, which it would otherwise hold.
    /// </summary>
    public void Settle()
    {
        _pending?.Release();
        _pending = null;
    }

    /// <summary>Stops a driver with its held pass left unread, and qualifies a new one, as a restart would.</summary>
    public async Task<InfraredLightsDriver> RestartAsync(InfraredLightsDriver stopping)
    {
        _pending = null;
        await stopping.DisposeAsync();
        var driver = NewDriver();
        await driver.QualifyAsync(CancellationToken.None);
        return driver;
    }

    /// <summary>Waits, in real time, for something the driver does on its own; fails if it never comes.</summary>
    public static async Task EventuallyAsync(Func<bool> condition)
    {
        var until = DateTime.UtcNow + Wait;
        while (!condition() && DateTime.UtcNow < until)
            await Task.Delay(TimeSpan.FromMilliseconds(10));

        Assert.That(condition(), Is.True);
    }

    /// <summary>The next pass, started on the clock and held at its read.</summary>
    private async Task<HeldCall> HeldPassAsync()
    {
        var held = Hardware.Hold(LightsCall.Read);
        Tick();
        await held.Reached.WaitAsync(Wait);
        return held;
    }

    /// <summary>A person's recommissioning of this driver, reached as the explicit interface it is.</summary>
    public static Task<RecommissioningAnswer> RecommissionAsync(InfraredLightsDriver driver) =>
        ((IRecommissions)driver).RecommissionAsync(CancellationToken.None);

    /// <summary>The bytes of every file in the history's folder, by name, to prove nothing was written.</summary>
    public Dictionary<string, byte[]> FolderBytes() =>
        Directory.EnumerateFiles(Folder).ToDictionary(file => Path.GetRelativePath(Folder, file), File.ReadAllBytes);

    /// <summary>The history file's text as it lies on the disk, to see the names its choices are written by.</summary>
    public string HistoryText() => File.ReadAllText(HistoryPath);

    /// <summary>The history on the disk, as a start would trust it.</summary>
    public ProtectionHistory SavedHistory()
    {
        var store = new HistoryStore(new HistoryLocation(Folder, Platform.CreateWriter));
        Assert.That(store.TryReadTrusted(out var history, out _), Is.True);
        return history!;
    }

    /// <summary>The lights' one health, as the driver answers it now.</summary>
    public static async Task<PartHealth> HealthOf(InfraredLightsDriver driver) =>
        (await driver.CheckHealthAsync(CancellationToken.None)).Single();

    /// <summary>Stops every driver made and takes the folder away.</summary>
    public void Dispose()
    {
        foreach (var driver in _drivers)
            driver.DisposeAsync().AsTask().Wait(Wait);
        Platform.Dispose();
        Directory.Delete(Folder, recursive: true);
    }
}
