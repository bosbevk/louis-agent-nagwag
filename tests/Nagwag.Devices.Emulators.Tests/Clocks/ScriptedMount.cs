using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Emulators.Tests.Clocks;

/// <summary>
/// A mount with no head, whose one aim ends when its test says, or never. Its loop has a thread of its own, as
/// the real driver's has, and answers one reading in each pass, unless the test holds it or lets it die.
/// </summary>
internal sealed class ScriptedMount : IAimMount, IDisposable
{
    private readonly TaskCompletionSource _landing = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _held = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly PeriodicTimer _timer;
    private int _answeredReads;

    /// <summary>A mount whose loop makes one pass each time this clock moves on by one.</summary>
    public ScriptedMount(TimeProvider clock, TimeSpan pass)
    {
        // Made here and not on the loop's thread, so no pass is lost before that has started.
        _timer = new PeriodicTimer(pass, clock);
        _ = Task.Factory.StartNew(Run, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    /// <summary>The pass its aim ends in, or none when only the test ends it.</summary>
    public int? LandsInPass { get; init; }

    /// <summary>The pass whose reading waits until the test lets it go, or none.</summary>
    public int? HoldsPass { get; init; }

    /// <summary>The last pass it reads in, or none when its loop never dies.</summary>
    public int? DiesAfterPass { get; init; }

    /// <summary>How many readings its loop has answered.</summary>
    public int AnsweredReads => Volatile.Read(ref _answeredReads);

    /// <summary>Done once the reading the test holds has been asked for.</summary>
    public Task Held => _held.Task;

    /// <inheritdoc />
    public AimAngles Aim { get; private set; } = AimAngles.Home;

    /// <inheritdoc />
    public AimReach Reach { get; } = new(new AngleRange(-35, 35), new AngleRange(-35, 35));

    /// <summary>Ends the aim now, whichever pass the loop is in.</summary>
    public void Land() => _landing.TrySetResult();

    /// <summary>Lets the held reading answer.</summary>
    public void LetGo() => _letGo.TrySetResult();

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>([PartHealth.Ok(DevicePart.HeadPosition)]);

    /// <summary>Refuses at once an aim given up on or past its reach, and ends any other as its test chose.</summary>
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
        if (!Reach.Allows(aim)) return Task.FromException(new ArgumentOutOfRangeException(nameof(aim), aim, null));

        Aim = aim;
        return _landing.Task;
    }

    /// <summary>Ends its loop, one that still holds a reading too.</summary>
    public void Dispose()
    {
        LetGo();
        _timer.Dispose();
    }

    /// <summary>Makes one pass for each time the clock moves on, until the mount is let go or its loop dies.</summary>
    private void Run()
    {
        for (int pass = 1; _timer.WaitForNextTickAsync().AsTask().GetAwaiter().GetResult(); pass++)
        {
            if (pass > DiesAfterPass) return;
            if (pass == HoldsPass)
            {
                _held.TrySetResult();
                _letGo.Task.GetAwaiter().GetResult();
            }

            // Before the reading counts, so a test can say exactly how many passes an aim took.
            if (pass == LandsInPass) Land();
            Interlocked.Increment(ref _answeredReads);
        }
    }
}
