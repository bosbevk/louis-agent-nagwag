using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Running;

/// <summary>
/// The camera over children a test plays by hand, which looks for other camera programs in what the test answers. It
/// counts its looks and its starts, and moves the clock from one look to the next.
/// </summary>
internal sealed class LookingCamera : IDisposable
{
    /// <summary>How long the camera waits between two looks.</summary>
    public static readonly TimeSpan LookPeriod = TimeSpan.FromMilliseconds(250);

    /// <summary>How long a test waits, in real time, for what happens off its own thread.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly List<FakeStillChild> _started = [];
    private int _looks;
    private int _starts;

    /// <summary>A camera that has taken no still yet, and finds nothing until the test says otherwise.</summary>
    public LookingCamera()
    {
        var start = FakeStillChild.StartingInto(_started);
        Hardware = new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional, Clock, arguments =>
        {
            var child = start(arguments);
            Interlocked.Increment(ref _starts);
            return child;
        }, () => Answer(Interlocked.Increment(ref _looks)));
    }

    /// <summary>The clock the camera waits by.</summary>
    public DeadlineClock Clock { get; } = new(new DateTimeOffset(2026, 12, 22, 21, 0, 0, TimeSpan.Zero));

    /// <summary>The camera itself.</summary>
    public RpicamCameraHardware Hardware { get; }

    /// <summary>What a look finds, given its number, the first being 1.</summary>
    public Func<int, RunningProgram?> Answer { get; set; } = _ => null;

    /// <summary>How often the camera looked.</summary>
    public int Looks => Volatile.Read(ref _looks);

    /// <summary>How many children were started.</summary>
    public int Starts => Volatile.Read(ref _starts);

    /// <summary>A camera that has given one still, so every look it still makes is a later one.</summary>
    public static async Task<LookingCamera> AfterItsFirstStillAsync()
    {
        var camera = new LookingCamera();
        await camera.TakeAStillAsync();
        return camera;
    }

    /// <summary>Asks for one usual still.</summary>
    public Task AskAsync(CancellationToken cancellationToken = default) =>
        Hardware.CaptureStillAsync(PictureRequest.Usual, cancellationToken);

    /// <summary>Takes one usual still to its end, and sees it come.</summary>
    public async Task TakeAStillAsync()
    {
        int starts = Starts;
        var asked = AskAsync();
        await SeeTheStillComeAsync(asked, starts + 1);
    }

    /// <summary>
    /// Waits for this many children to have been started, has the last one give a whole still, and sees this still
    /// come.
    /// </summary>
    public async Task SeeTheStillComeAsync(Task asked, int starts)
    {
        // A still that was refused starts nothing, so its own failure is what the test then says.
        await UntilAsync(() => Starts == starts || asked.IsFaulted, "the camera's child was never started");
        if (!asked.IsFaulted) _started[^1].Exit(0, FakeStillChild.CoolStill);
        Assert.That(await FakeStillChild.OutcomeOfAsync(asked), Is.Null);
    }

    /// <summary>Waits for the first child and has it end with this code, having said only this.</summary>
    public async Task EndAStillAsync(int exitCode, string said)
    {
        await UntilAsync(() => Starts == 1, "the camera's child was never started");
        _started[^1].Exit(exitCode, [], said);
    }

    /// <summary>
    /// What this still was refused with, after seeing that no child was started for it, with this many before it.
    /// </summary>
    public async Task<Exception?> RefusalOfAsync(Task asked, int startsBefore)
    {
        await UntilAsync(() => asked.IsCompleted || Starts > startsBefore, "the still was neither refused nor begun");
        Assert.That(Starts, Is.EqualTo(startsBefore), "a child was started");
        return await FakeStillChild.OutcomeOfAsync(asked);
    }

    /// <summary>
    /// Moves the clock on to the next look and waits for it, once the camera waits after its last one.
    /// </summary>
    public async Task MoveToTheNextLookAsync()
    {
        int looks = Looks;
        await UntilAsync(() => Clock.CountSet(LookPeriod) == looks, $"after look {looks} the camera never waited");
        Clock.Advance(LookPeriod);
        await UntilAsync(() => Looks == looks + 1, $"look {looks + 1} never came");
    }

    /// <summary>Whether this still waits for one more look or is over, once its last look has ended.</summary>
    public async Task<bool> WaitsForAnotherLookAsync(Task asked)
    {
        await UntilAsync(() => asked.IsCompleted || Clock.CountSet(LookPeriod) == Looks, "it neither waits nor ended");
        return !asked.IsCompleted;
    }

    /// <summary>Moves the clock on over this many looks, one at a time.</summary>
    public async Task MoveOverLooksAsync(int count)
    {
        for (int look = 0; look < count; look++)
            await MoveToTheNextLookAsync();
    }

    /// <summary>Lets the camera go.</summary>
    public void Dispose() => Hardware.Dispose();

    /// <summary>Waits, in real time, until this holds, and fails with these words when it never does.</summary>
    public static async Task UntilAsync(Func<bool> holds, string otherwise)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested) Assert.Fail(otherwise);
            await Task.Delay(TimeSpan.FromMilliseconds(1), CancellationToken.None).ConfigureAwait(false);
        }
    }
}
