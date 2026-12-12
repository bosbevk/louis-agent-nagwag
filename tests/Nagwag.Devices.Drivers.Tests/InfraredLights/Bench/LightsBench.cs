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
    private readonly Dictionary<HeldCall, int> _timersBeforeRead = [];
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
    public BenchClock Time { get; } = new(new DateTimeOffset(2026, 12, 9, 22, 0, 0, TimeSpan.Zero));

    /// <summary>The notes every driver on the bench sends.</summary>
    public RecordingJournal Journal { get; } = new();

    /// <summary>The history's full path.</summary>
    public string HistoryPath => Path.Combine(Folder, HistoryStore.HistoryName);

    /// <summary>The commit record's full path.</summary>
    public string CommitPath => Path.Combine(Folder, HistoryStore.CommitName);

    /// <summary>
    /// The pretend lights' limits with a switch that may take well past the stale age, for a test that holds a switch
    /// that long to see what else happens meanwhile.
    /// </summary>
    public static LightsLimits LimitsWithSlowSwitch()
    {
        var limits = PretendLightsHardware.ProvisionalLimits;
        return new LightsLimits(limits.CurrentLimitAmps, limits.DarkCurrentAmps, limits.HeatTripCelsius,
            limits.ClearingCelsius, limits.ClearingHold, limits.TripsToLockout, limits.TripWindow,
            limits.LedRatingCelsius, limits.SamplingPeriod, limits.ReadDeadline, switchDeadline: limits.StaleAge * 4,
            limits.StaleAge);
    }

    /// <summary>
    /// Limits whose stale age a test never reaches, so only a loop that has ended can make the watchdog act.
    /// </summary>
    public static LightsLimits LimitsWithStaleAgeOutOfReach()
    {
        var limits = PretendLightsHardware.ProvisionalLimits;
        return new LightsLimits(limits.CurrentLimitAmps, limits.DarkCurrentAmps, limits.HeatTripCelsius,
            limits.ClearingCelsius, limits.ClearingHold, limits.TripsToLockout, limits.TripWindow,
            limits.LedRatingCelsius, limits.SamplingPeriod, limits.ReadDeadline, limits.SwitchDeadline,
            staleAge: TimeSpan.FromDays(1));
    }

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
            _pending = HoldRead();
            await ReleaseAndTickAsync(reading);
            await ReadDeadlineAsync(_pending);
        }
    }

    /// <summary>Holds the next read, noting the clock's timers so far, so the read's deadline can be found.</summary>
    public HeldCall HoldRead()
    {
        var read = Hardware.Hold(LightsCall.Read);
        _timersBeforeRead[read] = Time.OneShotTimersMade;
        return read;
    }

    /// <summary>
    /// Lets a read held by <see cref="HoldRead"/> answer, waits until the driver has taken the answer, then moves the
    /// clock on one sampling period.
    /// </summary>
    public async Task ReleaseAndTickAsync(HeldCall read)
    {
        var deadline = await ReadDeadlineAsync(read);
        read.Release();
        await deadline.LetGo.WaitAsync(Wait);

        // The read's deadline is let go only after the pass has run to its end on the same thread, which holds while
        // nothing in a pass waits on hardware after its read; so this is never used while a read-back or another
        // port call is held.
        Tick();
    }

    /// <summary>
    /// Lets the held pass read and finish, before the test asks for the driver's turn, which it would otherwise hold;
    /// use <see cref="SettleAndTickAsync"/> when a tick follows.
    /// </summary>
    public void Settle()
    {
        _pending?.Release();
        _pending = null;
    }

    /// <summary>
    /// Lets the held pass read and finish, then moves the clock on one sampling period, for a test whose next pass
    /// takes no turn and holds no read the bench could wait on.
    /// </summary>
    public async Task SettleAndTickAsync()
    {
        Assert.That(_pending, Is.Not.Null);
        var held = _pending!;
        _pending = null;
        await ReleaseAndTickAsync(held);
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

    /// <summary>The next pass, started on the clock and held at its read, the read's deadline made.</summary>
    private async Task<HeldCall> HeldPassAsync()
    {
        var held = HoldRead();
        Tick();
        await ReadDeadlineAsync(held);
        return held;
    }

    /// <summary>The deadline a held read made, once the read has reached its hold; fails if it never comes.</summary>
    private async Task<WatchedTimer> ReadDeadlineAsync(HeldCall read)
    {
        await read.Reached.WaitAsync(Wait);
        var deadline = await Time.OneShotMadeAsync(_timersBeforeRead[read], Hardware.Limits.ReadDeadline, Wait);
        Assert.That(deadline, Is.Not.Null);
        return deadline!;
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
