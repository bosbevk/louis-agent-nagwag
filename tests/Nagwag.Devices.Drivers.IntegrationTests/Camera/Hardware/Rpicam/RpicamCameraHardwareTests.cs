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
/// whole while its errors flood, every failure is named by its cause, a child that writes too much or hangs is killed
/// and gone before the capture ends, and one that is called off runs on to its own end.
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

    private string _idFile = "";
    private string _cueFile = "";
    private RpicamScenario _scenario;

    /// <summary>
    /// A fresh file for the process ids of the children this test starts, and the name of one that is its cue.
    /// </summary>
    [SetUp]
    public void NameTheFiles()
    {
        _idFile = Path.Combine(Path.GetTempPath(), $"nagwag-still-{Guid.NewGuid():N}.pid");
        _cueFile = Path.ChangeExtension(_idFile, "cue");
        Environment.SetEnvironmentVariable(StillScript.IdFileVariable, _idFile);
        Environment.SetEnvironmentVariable(StillScript.CueFileVariable, _cueFile);
    }

    /// <summary>Kills any child a test left running, and fails naming the scenario that left it.</summary>
    [TearDown]
    public void KillAnyChildLeft()
    {
        Environment.SetEnvironmentVariable(StillScript.ScenarioVariable, null);
        Environment.SetEnvironmentVariable(StillScript.IdFileVariable, null);
        Environment.SetEnvironmentVariable(StillScript.CueFileVariable, null);
        var left = RunningChildren();
        foreach (var child in left)
        {
            child.Kill(entireProcessTree: true);
            child.Dispose();
        }

        File.Delete(_idFile);
        File.Delete(_cueFile);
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

    /// <summary>
    /// A capture called off before its child has written anything is read to its end all the same: the child finishes
    /// by itself, it is gone when the capture ends as cancelled, and the next capture answers.
    /// </summary>
    [Test]
    public async Task ACaptureCalledOff_EndsOnceItsChildHasFinished_AndTheNextAnswers()
    {
        // The next child, on a warm camera, gets room for a slow runner too.
        var hurriedOnce = Hurried with { WarmTimeout = Roomy.WarmTimeout };
        using var camera = Camera(hurriedOnce, RpicamScenario.JpegOnCue);
        using var callOff = new CancellationTokenSource();
        var capture = camera.CaptureStillAsync(PictureRequest.Usual, callOff.Token);
        await WaitForTheChildAsync();

        await callOff.CancelAsync();
        await File.WriteAllTextAsync(_cueFile, "");
        await Task.WhenAny(capture, Task.Delay(Patience));
        bool finished = (await File.ReadAllLinesAsync(_idFile)).Contains(StillScript.FinishedMark);

        Assert.Multiple(() =>
        {
            Assert.That(capture.IsCanceled, Is.True, $"the capture ended as {capture.Status}: {capture.Exception}");
            Assert.That(finished, Is.True, "the child was ended before it had finished");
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
            arguments => new ProcessStillChild(missing, arguments), () => null);

        var failure = await FailureOfAsync(camera);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Cause, Is.EqualTo(CameraCause.StartFailed));
            Assert.That(failure?.InnerException, Is.TypeOf<System.ComponentModel.Win32Exception>());
        });
    }

    /// <summary>The adapter over the stand-in, built beside the tests, playing this scenario.</summary>
    private RpicamCameraHardware Camera(StillSettings settings, RpicamScenario scenario)
    {
        Play(scenario);
        string folder = Path.GetDirectoryName(typeof(StillScript).Assembly.Location)!;
        string standIn = Path.Combine(folder, $"{typeof(StillScript).Assembly.GetName().Name}{AppHostEnding}");
        return new RpicamCameraHardware(settings, RpicamLimits.Provisional, TimeProvider.System,
            arguments => new ProcessStillChild(standIn, arguments), () => null);
    }

    /// <summary>The ending of a program's own launcher on this system.</summary>
    private static string AppHostEnding => OperatingSystem.IsWindows() ? ".exe" : "";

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

        var running = new List<Process>();
        foreach (string line in File.ReadAllLines(_idFile))
        {
            if (!int.TryParse(line, CultureInfo.InvariantCulture, out int id)) continue;
            var child = RunningProcess(id);
            if (child is not null) running.Add(child);
        }

        return running;
    }

    /// <summary>The process with this id while it still runs.</summary>
    private static Process? RunningProcess(int id)
    {
        Process child;
        try
        {
            child = Process.GetProcessById(id);
        }
        catch (ArgumentException)
        {
            // No process has that id any more.
            return null;
        }

        if (!child.HasExited) return child;
        child.Dispose();
        return null;
    }
}
