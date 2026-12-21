using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence;

/// <summary>
/// The pretend line can hold its reads as a pin stuck in the kernel would, blocking the thread that reads until the
/// test lets go, so a driver's watch can be tested against a read that never comes back.
/// </summary>
public sealed class PretendSensorLineTests
{
    /// <summary>How long a test waits, in real time, for what happens off its own thread.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private PretendSensorLine _line = null!;

    /// <summary>A fresh line for each test.</summary>
    [SetUp]
    public void MakeTheLine() => _line = new PretendSensorLine();

    /// <summary>Lets go of any read a test left held.</summary>
    [TearDown]
    public void LetTheReadsGo() => _line.LetGo();

    /// <summary>A held read blocks its thread and is counted, and once let go it answers the line's level.</summary>
    [Test]
    public async Task AHeldRead_BlocksUntilLetGo_ThenAnswersTheLevel()
    {
        _line.Set(true);
        _line.HoldReads();

        var reading = Task.Run(_line.Read);
        await UntilAsync(() => _line.HeldReads == 1, "The held read");
        var blocked = !reading.IsCompleted;
        _line.LetGo();
        var level = await reading.WaitAsync(Patience);

        Assert.That((blocked, level, _line.HeldReads, _line.Reads), Is.EqualTo((true, true, 0, 1)));
    }

    /// <summary>Once let go, later reads pass at once.</summary>
    [Test]
    public void AfterLetGo_ReadsPassAtOnce()
    {
        _line.HoldReads();
        _line.LetGo();

        Assert.That(Task.Run(_line.Read).Wait(Patience), Is.True);
    }

    /// <summary>Waits, in real time, until this holds, and fails naming what never came.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"{what} never came.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }
}
