using System.Diagnostics;
using System.Globalization;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam;

/// <summary>
/// The camera adapter over a real child, the stand-in for the still utility: a still bigger than a pipe comes back
/// whole while its errors flood, every failure is named by its cause, and a child that writes too much, hangs or is
/// called off is killed and gone before the capture ends.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class RpicamCameraHardwareTests
{
    /// <summary>How long a test waits in real time for a capture before it fails.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Settings for a child that hangs: ten seconds, enough for the stand-in to start on a slow runner and be seen
    /// before it is killed.
    /// </summary>
    private static readonly StillSettings Hurried = new() { ColdTimeout = TimeSpan.FromSeconds(10) };

    /// <summary>Settings with room for a cold start of the stand-in on a slow runner.</summary>
    private static readonly StillSettings Roomy = new()
    {
        WarmTimeout = RpicamLimits.Provisional.LongestTimeout,
        ColdTimeout = RpicamLimits.Provisional.LongestTimeout
    };

    /// <summary>The moment the stand-in's metadata names, to the tick.</summary>
    private static readonly DateTimeOffset WallClock =
        new DateTimeOffset(2026, 12, 22, 21, 0, 0, TimeSpan.Zero).AddTicks(1_234_567);

    /// <summary>
    /// How far apart the system's own records of one moment may be: a process's start and a file's writing are told by
    /// clocks that tick coarsely.
    /// </summary>
    private static readonly TimeSpan ClockSlack = TimeSpan.FromSeconds(1);

    /// <summary>The stand-in's name, as the system tells it for its process.</summary>
    private static readonly string StandInName = typeof(StillScript).Assembly.GetName().Name!;

    private string _idFile = "";
    private RpicamScenario _scenario;
    private DateTimeOffset _testStarted;

    /// <summary>A fresh file for the process ids of the children this test starts, and the moment it starts.</summary>
    [SetUp]
    public void NameTheIdFile()
    {
        _testStarted = TimeProvider.System.GetUtcNow();
        _idFile = Path.Combine(Path.GetTempPath(), $"nagwag-still-{Guid.NewGuid():N}.pid");
        Environment.SetEnvironmentVariable(StillScript.IdFileVariable, _idFile);
    }

    /// <summary>Kills any child a test left running, and fails naming the scenario that left it.</summary>
    [TearDown]
    public void KillAnyChildLeft()
    {
        Environment.SetEnvironmentVariable(StillScript.ScenarioVariable, null);
        Environment.SetEnvironmentVariable(StillScript.IdFileVariable, null);
        var left = RunningChildren();
        foreach (var child in left)
        {
            child.Kill(entireProcessTree: true);
            child.WaitForExit(Patience);
            child.Dispose();
        }

        File.Delete(_idFile);
        Assert.That(left, Is.Empty, $"the {_scenario.Wire()} scenario left its child running");
    }

    /// <summary>A still four times what a pipe holds comes back whole, with no time when no metadata follows.</summary>
    [Test]
    public async Task AStillBiggerThanAPipe_ComesBackWhole()
    {
        using var camera = Camera(Roomy, RpicamScenario.Jpeg);

        var still = await CaptureAsync(camera);

        Assert.Multiple(() =>
        {
            Assert.That(still.Jpeg, Is.EqualTo(ScriptedJpeg.Bytes));
            Assert.That(still.SensorTimeUtc, Is.Null);
        });
    }

    /// <summary>A still written after a flood of errors comes back whole, since errors are read as they come.</summary>
    [Test]
    public async Task AStillAfterAFloodOfErrors_ComesBackWhole()
    {
        using var camera = Camera(Roomy, RpicamScenario.StderrFlood);

        Assert.That((await CaptureAsync(camera)).Jpeg, Is.EqualTo(ScriptedJpeg.Bytes));
    }

    /// <summary>
    /// A still followed by its metadata comes back judged on its own bytes, a thumbnail's end marker inside it never
    /// splitting it, and the sensor's time read exactly, from short metadata or from more than a pipe holds.
    /// </summary>
    [TestCase(RpicamScenario.JpegWithMetadata)]
    [TestCase(RpicamScenario.ThumbnailThenMetadata)]
    [TestCase(RpicamScenario.LongMetadata)]
    public async Task AStillWithItsMetadata_ComesBackWhole_WithTheSensorsTime(RpicamScenario scenario)
    {
        using var camera = Camera(Roomy, scenario);
        var written = scenario == RpicamScenario.ThumbnailThenMetadata
            ? ScriptedJpeg.WithThumbnail
            : ScriptedJpeg.Bytes;

        var still = await StillOfAsync(camera);

        Assert.Multiple(() =>
        {
            Assert.That(still.Jpeg, Is.EqualTo(written));
            Assert.That(still.SensorTimeUtc, Is.EqualTo(WallClock));
        });
    }

    /// <summary>A still whose metadata holds a time no reader can read comes back whole, only with no time.</summary>
    [Test]
    public async Task AStillWithJunkMetadata_ComesBackWhole_WithNoTime()
    {
        using var camera = Camera(Roomy, RpicamScenario.JunkMetadata);

        var still = await StillOfAsync(camera);

        Assert.Multiple(() =>
        {
            Assert.That(still.Jpeg, Is.EqualTo(ScriptedJpeg.Bytes));
            Assert.That(still.SensorTimeUtc, Is.Null);
        });
    }

    /// <summary>
    /// The cap counts the metadata too: a still that fits under it, followed by metadata that doesn't, is killed as
    /// oversized and gone before the capture ends.
    /// </summary>
    [Test]
    public async Task AStillWhoseMetadataPassesTheCap_IsKilledAsOversized_AndGone()
    {
        var tight = Roomy with { JpegCapBytes = ScriptedJpeg.Length + ScriptedMetadata.LongLength / 2 };
        using var camera = Camera(tight, RpicamScenario.LongMetadata);

        var failure = await FailureOfAsync(camera);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Cause, Is.EqualTo(CameraCause.JpegOversized));
            Assert.That(AnyChildRuns(), Is.False, "the child still runs");
        });
    }

    /// <summary>
    /// A camera another process holds fails as held elsewhere, a fault, with the utility's words; any other failing
    /// exit as an exit failure; and a clean exit with nothing or junk as an invalid still, bad readings.
    /// </summary>
    [TestCase(RpicamScenario.CameraHeld, CameraCause.HeldElsewhere, PartReason.HardwareFault)]
    [TestCase(RpicamScenario.ExitFailure, CameraCause.ExitFailed, PartReason.HardwareFault)]
    [TestCase(RpicamScenario.NoOutput, CameraCause.JpegInvalid, PartReason.BadReadings)]
    [TestCase(RpicamScenario.NotJpeg, CameraCause.JpegInvalid, PartReason.BadReadings)]
    public async Task AChildThatEndsBadly_IsNamedByItsCause(RpicamScenario scenario, CameraCause cause,
        PartReason reason)
    {
        using var camera = Camera(Roomy, scenario);

        var failure = await FailureOfAsync(camera);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Cause, Is.EqualTo(cause));
            Assert.That(failure?.Reason, Is.EqualTo(reason));
        });
    }

    /// <summary>The utility's words on a held camera travel with the failure, for the device's log.</summary>
    [Test]
    public async Task AHeldCamera_CarriesTheUtilitysWords()
    {
        using var camera = Camera(Roomy, RpicamScenario.CameraHeld);

        var failure = await FailureOfAsync(camera);

        Assert.That(failure?.Detail ?? "", Does.Contain(StillScript.CameraHeldError));
    }

    /// <summary>A child that writes without end is killed at the cap, and gone before the capture ends.</summary>
    [Test]
    public async Task AChildThatWritesWithoutEnd_IsKilledAtTheCap_AndGone()
    {
        using var camera = Camera(Roomy, RpicamScenario.Oversized);

        var failure = await FailureOfAsync(camera);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Cause, Is.EqualTo(CameraCause.JpegOversized));
            Assert.That(AnyChildRuns(), Is.False, "the child still runs");
        });
    }

    /// <summary>
    /// A child that hangs, seen running first, is killed once its time runs out, gone before the capture ends, and
    /// named timed out, with what it said before it hung.
    /// </summary>
    [Test]
    public async Task AChildThatHangs_IsKilledAtItsTime_AndGone()
    {
        using var camera = Camera(Hurried, RpicamScenario.Hang);

        // Seen to run before its time is up, so a child that is gone afterwards was there to be killed.
        var failing = FailureOfAsync(camera);
        await WaitForTheChildAsync();
        var failure = await failing;

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Cause, Is.EqualTo(CameraCause.TimedOut));
            Assert.That(failure?.Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(failure?.Detail ?? "", Does.Contain(StillScript.OtherError));
            Assert.That(AnyChildRuns(), Is.False, "the child still runs");
        });
    }

    /// <summary>A capture called off mid-way throws once its child is gone, and the next capture answers.</summary>
    [Test]
    public async Task ACaptureCalledOff_ThrowsOnceItsChildIsGone_AndTheNextAnswers()
    {
        using var camera = Camera(Roomy, RpicamScenario.Hang);
        using var callOff = new CancellationTokenSource();
        var capture = camera.CaptureStillAsync(PictureRequest.Usual, callOff.Token);
        await WaitForTheChildAsync();
        bool seenRunning = AnyChildRuns();

        await callOff.CancelAsync();
        Assert.That(async () => await capture.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.Multiple(() =>
        {
            // Judged only now, so a child that goes unseen is still called off and never left behind.
            Assert.That(seenRunning, Is.True, "the running child wasn't seen, so seeing none afterwards says nothing");
            Assert.That(AnyChildRuns(), Is.False, "the child still runs");
        });

        Play(RpicamScenario.Jpeg);
        Assert.That((await CaptureAsync(camera)).Jpeg, Is.EqualTo(ScriptedJpeg.Bytes));
    }

    /// <summary>A program that isn't there fails the capture as a start failure, with the system's reason.</summary>
    [Test]
    public async Task AProgramThatIsNotThere_FailsAsStartFailed()
    {
        string missing = Path.Combine(Path.GetTempPath(), $"nagwag-no-still-{Guid.NewGuid():N}");
        using var camera = new RpicamCameraHardware(Roomy, RpicamLimits.Provisional, TimeProvider.System,
            arguments => new ProcessStillChild(missing, arguments));

        var failure = await FailureOfAsync(camera);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Cause, Is.EqualTo(CameraCause.StartFailed));
            Assert.That(failure?.InnerException, Is.TypeOf<System.ComponentModel.Win32Exception>());
        });
    }

    /// <summary>
    /// Only a process with the stand-in's name, started after this test began and before its id was written down, is
    /// one of this test's children. The seconds count from the test's start, and the id is written at ten.
    /// </summary>
    [TestCase(true, 5, true)]
    [TestCase(true, -1, true, Description = "Within the clocks' slack before the test")]
    [TestCase(true, 11, true, Description = "Within the clocks' slack after the id was written")]
    [TestCase(false, 5, false, Description = "Another program that got the number")]
    [TestCase(true, -2, false, Description = "An earlier run's stand-in")]
    [TestCase(true, 12, false, Description = "Another run's stand-in that got the number after ours ended")]
    public void OnlyAStandInStartedInThisTest_IsItsChild(bool hasItsName, int startedAfter, bool isItsChild)
    {
        string name = hasItsName ? StandInName : "somebody-elses-program";
        var started = _testStarted.AddSeconds(startedAfter);

        Assert.That(FitsThisTest(name, started, _testStarted.AddSeconds(10)), Is.EqualTo(isItsChild));
    }

    /// <summary>
    /// A running program that doesn't fit, by its name or by when it started, counts as gone, so no kill of the
    /// children reaches it. The test starts it, and ends it itself.
    /// </summary>
    [TestCase(false, 0, Description = "The stand-in run through dotnet, so a process of another name")]
    [TestCase(true, -60, Description = "A stand-in that started after the id was written")]
    public void ARunningProgramThatDoesNotFit_CountsAsGone(bool hasItsName, int idWrittenIn)
    {
        using var program = StartOneOfItsOwn(hasItsName);
        try
        {
            using var found = RunningChild(program.Id, TimeProvider.System.GetUtcNow().AddSeconds(idWrittenIn));

            Assert.Multiple(() =>
            {
                Assert.That(program.HasExited, Is.False, "it had ended, so finding none says nothing");
                Assert.That(found, Is.Null);
            });
        }
        finally
        {
            program.Kill(entireProcessTree: true);
            program.WaitForExit(Patience);
        }
    }

    /// <summary>One with no process behind it is not this test's child, and asking about it throws nothing.</summary>
    [Test]
    public void AProcessWithNothingBehindIt_IsNotThisTestsChild()
    {
        using var process = new Process();
        bool? isItsChild = null;

        Assert.That(() => isItsChild = IsThisTestsChild(process, _testStarted), Throws.Nothing);

        Assert.That(isItsChild, Is.False);
    }

    /// <summary>The adapter over the stand-in, built beside the tests, playing this scenario.</summary>
    private RpicamCameraHardware Camera(StillSettings settings, RpicamScenario scenario)
    {
        Play(scenario);
        return new RpicamCameraHardware(settings, RpicamLimits.Provisional, TimeProvider.System,
            arguments => new ProcessStillChild(StandInPath, arguments));
    }

    /// <summary>The stand-in's own launcher, built beside the tests.</summary>
    private static string StandInPath => Path.Combine(
        Path.GetDirectoryName(typeof(StillScript).Assembly.Location)!, $"{StandInName}{AppHostEnding}");

    /// <summary>The ending of a program's own launcher on this system.</summary>
    private static string AppHostEnding => OperatingSystem.IsWindows() ? ".exe" : "";

    /// <summary>
    /// A hung stand-in the test starts for itself, as its own program or through dotnet. Its id never goes into the
    /// file, so no kill of the children sees it.
    /// </summary>
    private static Process StartOneOfItsOwn(bool hasItsName)
    {
        var start = hasItsName
            ? new ProcessStartInfo(StandInPath)
            : new ProcessStartInfo("dotnet", [typeof(StillScript).Assembly.Location]);
        start.RedirectStandardError = true;
        start.Environment.Remove(StillScript.IdFileVariable);
        start.Environment[StillScript.ScenarioVariable] = RpicamScenario.Hang.Wire();
        return Process.Start(start)!;
    }

    /// <summary>Names the scenario the next child plays.</summary>
    private void Play(RpicamScenario scenario)
    {
        _scenario = scenario;
        Environment.SetEnvironmentVariable(StillScript.ScenarioVariable, scenario.Wire());
    }

    /// <summary>One capture, which must finish within the test's patience.</summary>
    private static async Task<CameraStill> CaptureAsync(RpicamCameraHardware camera) =>
        await camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None).WaitAsync(Patience);

    /// <summary>One capture that must give a still; a capture failure fails the test, naming its cause.</summary>
    private static async Task<CameraStill> StillOfAsync(RpicamCameraHardware camera)
    {
        try
        {
            return await CaptureAsync(camera);
        }
        catch (CaptureFailedException failure)
        {
            Assert.Fail($"the capture failed as {failure.Cause.Wire()}, not with a still");
            throw;
        }
    }

    /// <summary>The capture's failure, or none when it gave a still; any other throw fails the test.</summary>
    private static async Task<CaptureFailedException?> FailureOfAsync(RpicamCameraHardware camera)
    {
        try
        {
            await CaptureAsync(camera);
            return null;
        }
        catch (CaptureFailedException failure)
        {
            return failure;
        }
        catch (Exception other)
        {
            Assert.Fail($"the capture threw {other.GetType().Name}, not a capture failure");
            return null;
        }
    }

    /// <summary>Waits until the child has written its process id.</summary>
    private async Task WaitForTheChildAsync()
    {
        var waited = Stopwatch.StartNew();
        while (!File.Exists(_idFile) || new FileInfo(_idFile).Length == 0)
        {
            Assert.That(waited.Elapsed, Is.LessThan(Patience), "the child never wrote its process id");
            await Task.Delay(TimeSpan.FromMilliseconds(20));
        }
    }

    /// <summary>Whether any child this test started still runs.</summary>
    private bool AnyChildRuns()
    {
        var running = RunningChildren();
        running.ForEach(child => child.Dispose());
        return running.Count > 0;
    }

    /// <summary>Every child that wrote its id in this test and still runs.</summary>
    private List<Process> RunningChildren()
    {
        if (!File.Exists(_idFile)) return [];

        // A child may still hold the file open just after it wrote its id, so the read shares it with a writer.
        using var written = new FileStream(_idFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(written);
        string ids = reader.ReadToEnd();
        var idsWritten = new DateTimeOffset(File.GetLastWriteTimeUtc(_idFile));

        var running = new List<Process>();
        foreach (string line in ids.Split('\n'))
        {
            if (!int.TryParse(line, CultureInfo.InvariantCulture, out int id)) continue;
            var child = RunningChild(id, idsWritten);
            if (child is not null) running.Add(child);
        }

        return running;
    }

    /// <summary>
    /// The child with this id while it still runs, or none once it is gone, even if another program has its id now.
    /// </summary>
    private Process? RunningChild(int id, DateTimeOffset idsWritten)
    {
        Process process;
        try
        {
            process = Process.GetProcessById(id);
        }
        catch (ArgumentException)
        {
            // No process has that id any more.
            return null;
        }

        if (IsThisTestsChild(process, idsWritten)) return process;
        process.Dispose();
        return null;
    }

    /// <summary>
    /// Whether this process still runs and is a stand-in this test started; one the system won't tell of is not.
    /// </summary>
    private bool IsThisTestsChild(Process process, DateTimeOffset idsWritten)
    {
        try
        {
            // Opened first and held: Windows gives no other program the id while it is, so a kill later hits this one.
            _ = process.SafeHandle;
            return !process.HasExited &&
                   FitsThisTest(process.ProcessName, new DateTimeOffset(process.StartTime), idsWritten);
        }
        catch (Exception withheld) when (withheld is InvalidOperationException
                                             or System.ComponentModel.Win32Exception)
        {
            // It ended while it was asked, or the system won't tell of it.
            return false;
        }
    }

    /// <summary>
    /// Whether a process of this name and start can be one that wrote its id in this test, by this moment.
    /// </summary>
    private bool FitsThisTest(string name, DateTimeOffset started, DateTimeOffset idsWritten)
    {
        // An id is given again only once its process has ended, so whoever got it next started after it was written.
        return string.Equals(name, StandInName, StringComparison.Ordinal) &&
               started >= _testStarted - ClockSlack && started <= idsWritten + ClockSlack;
    }
}
