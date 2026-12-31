using System.Diagnostics;
using System.Globalization;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;
using Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Running;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Children;

/// <summary>
/// What becomes of a camera program when the program that started it dies with no chance to end anything. The open
/// camera's goes too, and a photo's runs on to its own end.
/// </summary>
/// <remarks>
/// The parent has to be a program that a test can kill, so it is these same tests, started once more to run one test.
/// </remarks>
[Category("Integration")]
[NonParallelizable]
public sealed class LostParentTests
{
    /// <summary>The variable that makes this run the parent, and says whether its program can be asked.</summary>
    private const string ParentVariable = "NAGWAG_LOST_PARENT";

    /// <summary>How long a program is watched that should run on.</summary>
    private static readonly TimeSpan Watched = TimeSpan.FromSeconds(2);

    /// <summary>
    /// The parent is killed at once, as by <c>kill -9</c>. An open camera's program, which never ends by itself, goes
    /// with it. A photo's is left to finish, since a kill in the middle of a photo can leave the camera stuck.
    /// </summary>
    [Test]
    public async Task AParentThatIsKilled_TakesTheOpenCamerasProgramAlone([Values] bool canBeAsked)
    {
        using var standIn = new StandInStill(RpicamScenario.Hang);
        using var parent = StartAParent(canBeAsked);
        try
        {
            int id = await standIn.ReadIdAsync();
            Assert.That(IsRunning(standIn, id), Is.True, "the program never ran");

            // On Linux this is the signal that no program can catch.
            parent.Kill();
            parent.WaitForExit(StandInStill.Patience);

            await AssertItFollowsAsync(standIn, id, follows: canBeAsked);
        }
        finally
        {
            End(parent);
        }
    }

    /// <summary>
    /// The same while the open camera's program stands still under <c>kill -STOP</c>, when it can hear nobody.
    /// </summary>
    [Test]
    public async Task AParentThatIsKilled_TakesAProgramThatStandsStill()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Ignore("Only Linux can make a program stand still by a signal, so this runs there.");
            return;
        }

        using var standIn = new StandInStill(RpicamScenario.Hang);
        using var parent = StartAParent(canBeAsked: true);
        try
        {
            int id = await standIn.ReadIdAsync();
            await StandStillAsync(id);

            parent.Kill();
            parent.WaitForExit(StandInStill.Patience);

            await AssertItFollowsAsync(standIn, id, follows: true);
        }
        finally
        {
            End(parent);
        }
    }

    /// <summary>
    /// No test of its own: it is the parent, which starts a program as the camera does and holds it until it is
    /// killed. In any other run it is Ignored.
    /// </summary>
    [Test]
    public async Task TheParent_HoldsItsProgram()
    {
        if (!bool.TryParse(Environment.GetEnvironmentVariable(ParentVariable), out bool canBeAsked))
        {
            Assert.Ignore("This is the parent that another test starts, so it does nothing by itself.");
            return;
        }

        using var program = new ProcessCameraChild(StandInStill.ProgramFile, [], canBeAsked);
        await program.WaitForExitAsync(CancellationToken.None).WaitAsync(StandInStill.Patience);
    }

    /// <summary>Starts these tests again as a program that is the parent and nothing else.</summary>
    private static Process StartAParent(bool canBeAsked)
    {
        string built = typeof(LostParentTests).Assembly.Location;
        string itsPart = $"{nameof(LostParentTests)}.{nameof(TheParent_HoldsItsProgram)}";
        var start = new ProcessStartInfo(Path.ChangeExtension(built, OperatingSystem.IsWindows() ? ".exe" : null))
        {
            ArgumentList = { "--filter", $"FullyQualifiedName~{itsPart}" }
        };
        start.Environment[ParentVariable] = canBeAsked.ToString(CultureInfo.InvariantCulture);
        return Process.Start(start)!;
    }

    /// <summary>
    /// Sees that the program with this number goes soon after its parent, or that it still runs a while later.
    /// </summary>
    private static async Task AssertItFollowsAsync(StandInStill standIn, int id, bool follows)
    {
        var waited = Stopwatch.StartNew();
        while (IsRunning(standIn, id) && waited.Elapsed < Watched)
            await Task.Delay(TimeSpan.FromMilliseconds(20));

        Assert.That(IsRunning(standIn, id), Is.EqualTo(!follows), "whether the program still runs");
    }

    /// <summary>Whether that program of the stand-in's still runs.</summary>
    private static bool IsRunning(StandInStill standIn, int id)
    {
        using var running = standIn.FindRunning(id);
        return running is not null;
    }

    /// <summary>Makes the program with this number stand still.</summary>
    private static async Task StandStillAsync(int id)
    {
        using var stop = Process.Start("/bin/kill", ["-STOP", id.ToString(CultureInfo.InvariantCulture)]);
        await stop.WaitForExitAsync().WaitAsync(StandInStill.Patience);
        Assert.That(stop.ExitCode, Is.Zero, "the program couldn't be made to stand still");
    }

    /// <summary>Ends a parent that a failed test left.</summary>
    private static void End(Process parent)
    {
        if (parent.HasExited) return;
        parent.Kill();
        parent.WaitForExit(StandInStill.Patience);
    }
}
