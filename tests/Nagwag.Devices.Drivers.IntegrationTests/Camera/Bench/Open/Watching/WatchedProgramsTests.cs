using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;
using static Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.StagedCameraRig;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Watching;

/// <summary>
/// A run can say of each program the camera started whether it ended by itself or was killed, and never guesses.
/// </summary>
[Category("Integration")]
public sealed class WatchedProgramsTests
{
    /// <summary>One that ended before anybody killed it ended by itself, though a late kill still comes.</summary>
    [Test]
    public async Task AProgramThatWent_EndedByItself()
    {
        var programs = new WatchedPrograms();
        var program = Start(programs, ChildScript.GivesAStill);

        await program.WaitForExitAsync(CancellationToken.None);
        program.Kill();

        Assert.That(programs.Ends, Is.EqualTo(new[] { WatchedPrograms.ProgramEnd.ByItself }));
    }

    /// <summary>One that ran until its kill was killed, and each start keeps its own place.</summary>
    [Test]
    public async Task AProgramThatRanOn_WasKilled()
    {
        var programs = new WatchedPrograms();
        var first = Start(programs, ChildScript.GivesAStill);
        await first.WaitForExitAsync(CancellationToken.None);
        var second = Start(programs, ChildScript.EndsAtItsKill);

        second.Kill();
        await second.WaitForExitAsync(CancellationToken.None);

        Assert.That(programs.Ends,
            Is.EqualTo(new[] { WatchedPrograms.ProgramEnd.ByItself, WatchedPrograms.ProgramEnd.Killed }));
    }

    /// <summary>One that nobody saw go isn't said to have gone, though it was killed.</summary>
    [Test]
    public void AProgramThatOutlivesItsKill_IsNotSeenGone()
    {
        var programs = new WatchedPrograms();

        Start(programs, ChildScript.OutlivesItsKill).Kill();

        Assert.That(programs.Ends, Is.EqualTo(new[] { WatchedPrograms.ProgramEnd.NotSeenGone }));
    }

    /// <summary>Starts a program that is no process, watched.</summary>
    private static ICameraChild Start(WatchedPrograms programs, ChildScript script) =>
        programs.Watching(_ => new ScriptedChild(script))([]);
}
