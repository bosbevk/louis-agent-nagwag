using System.Diagnostics;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Running;

/// <summary>
/// Which running programs a test may end: only a stand-in it started itself, told by its number, its name and its
/// start. Anything else is left running.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class StandInChildrenTests
{
    /// <summary>The moment a made-up test began, for the cases that start no program.</summary>
    private static readonly DateTimeOffset TestStarted = new(2026, 12, 27, 21, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Only a process with the stand-in's name, started after the test began and before its number was written down, is
    /// one of the test's children. The seconds count from the test's start, and the number is written at ten.
    /// </summary>
    [TestCase(true, 5, true)]
    [TestCase(true, -1, true, Description = "Within the clocks' slack before the test")]
    [TestCase(true, 11, true, Description = "Within the clocks' slack after the number was written")]
    [TestCase(false, 5, false, Description = "Another program that got the number")]
    [TestCase(true, -2, false, Description = "An earlier run's stand-in")]
    [TestCase(true, 12, false, Description = "Another run's stand-in that got the number after ours ended")]
    public void OnlyAStandInStartedInTheTest_IsItsChild(bool hasItsName, int startedAfter, bool isItsChild)
    {
        var children = new StandInChildren(TestStarted);
        string name = hasItsName ? StandInStill.Name : "somebody-elses-program";
        var started = TestStarted.AddSeconds(startedAfter);

        Assert.That(children.Fits(name, started, TestStarted.AddSeconds(10)), Is.EqualTo(isItsChild));
    }

    /// <summary>One with no process behind it is not a test's child, and asking about it throws nothing.</summary>
    [Test]
    public void AProcessWithNothingBehindIt_IsNotATestsChild()
    {
        var children = new StandInChildren(TestStarted);
        using var process = new Process();
        bool? isItsChild = null;

        Assert.That(() => isItsChild = children.Includes(process, TestStarted), Throws.Nothing);

        Assert.That(isItsChild, Is.False);
    }

    /// <summary>A stand-in the test started, which wrote down its number, is ended once it is let go.</summary>
    [Test]
    public async Task AStandInTheTestStarted_IsEnded_WhenTheStandInIsLetGo()
    {
        using var standIn = new StandInStill(RpicamScenario.Hang);
        using var program = Process.Start(
            new ProcessStartInfo(StandInStill.ProgramFile) { RedirectStandardError = true })!;
        try
        {
            await standIn.ReadIdAsync();

            standIn.Dispose();

            Assert.That(program.HasExited, Is.True, "letting the stand-in go left its child running");
        }
        finally
        {
            program.Kill(entireProcessTree: true);
            program.WaitForExit(StandInStill.Patience);
        }
    }

    /// <summary>
    /// A running program that doesn't fit, by its name or by when it started, is left running when the stand-in is let
    /// go, though its number stands in the file. The test starts it, and ends it itself.
    /// </summary>
    [TestCase(false, 0, Description = "The stand-in run through dotnet, so a process of another name")]
    [TestCase(true, -60, Description = "A stand-in that started after the number was written")]
    public void AProgramThatDoesNotFit_IsLeftRunning_WhenTheStandInIsLetGo(bool hasItsName, int writtenIn)
    {
        using var standIn = new StandInStill(RpicamScenario.Hang);
        string idFile = Environment.GetEnvironmentVariable(StillScript.IdFileVariable)!;
        using var program = StandInStill.StartUnlisted(hasItsName);
        try
        {
            File.WriteAllText(idFile, $"{program.Id}\n");
            File.SetLastWriteTimeUtc(idFile, TimeProvider.System.GetUtcNow().AddSeconds(writtenIn).UtcDateTime);

            standIn.Dispose();

            Assert.That(program.HasExited, Is.False, "letting the stand-in go ended it");
        }
        finally
        {
            program.Kill(entireProcessTree: true);
            program.WaitForExit(StandInStill.Patience);
        }
    }
}
