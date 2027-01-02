using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;
using Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Fakes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Feed;

/// <summary>
/// The open camera's port over programs a test plays by hand, each with an input it can be asked to end on, on a fake
/// clock. It keeps every program started, in order.
/// </summary>
internal sealed class OpenedProgram : IDisposable
{
    /// <summary>How long real time is given for something the test has already decided to happen.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly Lock _gate = new();
    private readonly List<FakeStillChild> _started = [];

    /// <summary>A port on these settings and the camera's own limits, that has started nothing yet.</summary>
    public OpenedProgram(FeedSettings? settings = null)
    {
        // Its count starts near nothing, as a board's does. The usual one starts so high that no long holds it in
        // nanoseconds.
        Clock = new FakeTimeProvider(DateTimeOffset.MinValue.AddHours(1));
        var vacancy = new VacancyCheck(() => InTheWay, RpicamLimits.Provisional.LeftoverWait, Clock);
        Port = new RpicamFeedPort(vacancy, settings ?? new FeedSettings(new StillSettings()),
            RpicamLimits.Provisional, FeedLimits.Provisional, Clock, Start);
    }

    /// <summary>The clock everything here is on.</summary>
    public FakeTimeProvider Clock { get; }

    /// <summary>The port.</summary>
    public RpicamFeedPort Port { get; }

    /// <summary>The camera program somebody else runs, or none.</summary>
    public RunningProgram? InTheWay { get; set; }

    /// <summary>What the next start throws, or none.</summary>
    public Exception? StartFailure { get; set; }

    /// <summary>How many programs were started.</summary>
    public int Starts
    {
        get
        {
            lock (_gate)
                return _started.Count;
        }
    }

    /// <summary>The program that start gave, counting from one, waited for in real time.</summary>
    public async Task<FakeStillChild> StartedAsync(int number)
    {
        await BecomesAsync(() => Starts >= number, $"program {number} was never started");
        return ProgramAt(number);
    }

    /// <summary>The program that start gave, which is there already.</summary>
    private FakeStillChild ProgramAt(int number)
    {
        lock (_gate)
            return _started[number - 1];
    }

    /// <summary>An open feed whose first picture was read, and its program.</summary>
    public async Task<(ICameraFeed Feed, FakeStillChild Program)> OpenAsync()
    {
        int number = Starts + 1;
        var opening = Port.OpenAsync(CancellationToken.None);
        var program = await StartedAsync(number);
        SendPicture(program);
        var feed = await opening.WaitAsync(Patience);
        await feed.ReadAsync(CancellationToken.None).WaitAsync(Patience);
        return (feed, program);
    }

    /// <summary>Lets this program send a picture a moment after the last one.</summary>
    public void SendPicture(FakeStillChild program)
    {
        Clock.Advance(TimeSpan.FromMilliseconds(100));
        program.WriteOutput(WrittenByTheCamera.PictureAt(Clock));
    }

    /// <summary>Waits until this program was asked to end.</summary>
    public static Task AskedAsync(FakeStillChild program) => ((ScriptedInput)program.Input!).Asked.WaitAsync(Patience);

    /// <summary>What this program heard on its input.</summary>
    public static string HeardBy(FakeStillChild program) => ((ScriptedInput)program.Input!).Received;

    /// <summary>Why this call failed as a capture, or none when it ended in any other way.</summary>
    public static async Task<CameraCause?> CauseOfAsync(Task call) =>
        (await FakeStillChild.OutcomeOfAsync(call) as CaptureFailedException)?.Cause;

    /// <summary>Waits until this holds, failing with these words if it doesn't in real time.</summary>
    public static async Task BecomesAsync(Func<bool> holds, string otherwise) =>
        Assert.That(await Task.Run(() => SpinWait.SpinUntil(holds, Patience)), Is.True, otherwise);

    /// <summary>Lets the port go.</summary>
    public void Dispose() => Port.Dispose();

    /// <summary>Starts one more program that can be asked to end, or fails to.</summary>
    private FakeStillChild Start(IReadOnlyList<string> arguments)
    {
        if (StartFailure is not null) throw StartFailure;

        lock (_gate)
        {
            FakeStillChild.StartingInto(_started)(arguments);
            _started[^1].Input = new ScriptedInput();
            return _started[^1];
        }
    }
}
