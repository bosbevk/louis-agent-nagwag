using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Camera;

/// <summary>
/// The camera driver's notes on the device's log: one line for each, in the program's own words, at the level its
/// finding is given, a failed still told by its cause, with what came with the failure on the same line, cleaned.
/// </summary>
public sealed class CameraLogTests
{
    /// <summary>Each finding's level: a child that may hold the camera an error, a recovery information.</summary>
    private static readonly IReadOnlyDictionary<CameraFinding, LogLevel> Levels =
        new Dictionary<CameraFinding, LogLevel>
        {
            [CameraFinding.StillFailed] = LogLevel.Warning,
            [CameraFinding.ModuleProvedAgain] = LogLevel.Information,
            [CameraFinding.ChildOutlivedStop] = LogLevel.Error,
            [CameraFinding.SensorTimeMissing] = LogLevel.Warning,
            [CameraFinding.SensorTimeOutsideCall] = LogLevel.Warning,
            [CameraFinding.CameraLost] = LogLevel.Warning,
            [CameraFinding.StaysOn] = LogLevel.Error,
            [CameraFinding.AnotherProgram] = LogLevel.Warning,
            [CameraFinding.CoolingPhotoTaken] = LogLevel.Information,
            [CameraFinding.RoundBroke] = LogLevel.Warning,
            [CameraFinding.Opened] = LogLevel.Information
        };

    /// <summary>Each cause of a failed still, with its own line and level.</summary>
    private static readonly IReadOnlyDictionary<CameraCause, (LogLevel Level, CameraMessage Message)> Causes =
        new Dictionary<CameraCause, (LogLevel, CameraMessage)>
        {
            [CameraCause.StartFailed] = (LogLevel.Warning, CameraMessage.StillStartFailed),
            [CameraCause.ExitFailed] = (LogLevel.Warning, CameraMessage.StillExitFailed),
            [CameraCause.NoCameraMemory] = (LogLevel.Warning, CameraMessage.StillNoMemory),
            [CameraCause.HeldElsewhere] = (LogLevel.Warning, CameraMessage.CameraHeldElsewhere),
            [CameraCause.JpegInvalid] = (LogLevel.Warning, CameraMessage.StillNotWhole),
            [CameraCause.JpegOversized] = (LogLevel.Warning, CameraMessage.StillOversized),
            [CameraCause.TimeInvalid] = (LogLevel.Warning, CameraMessage.StillTimeInvalid),
            [CameraCause.TimedOut] = (LogLevel.Warning, CameraMessage.StillTimedOut),
            [CameraCause.ReadFailed] = (LogLevel.Warning, CameraMessage.StillReadFailed),
            [CameraCause.Unreapable] = (LogLevel.Error, CameraMessage.StillUnreapable)
        };

    /// <summary>Every finding the driver can note.</summary>
    private static IEnumerable<CameraFinding> AllFindings() => Enum.GetValues<CameraFinding>();

    /// <summary>Every cause a still can fail for.</summary>
    private static IEnumerable<CameraCause> AllCauses() => Enum.GetValues<CameraCause>();

    /// <summary>A finding writes exactly one line, at the level this test's table gives it.</summary>
    [TestCaseSource(nameof(AllFindings))]
    public void AFinding_WritesOneLineAtItsLevel(CameraFinding finding)
    {
        var lines = LinesOf(new CameraNote(DevicePart.CameraModule, finding, SensorTimeUtc: DateTimeOffset.UnixEpoch));

        Assert.Multiple(() =>
        {
            Assert.That(Levels, Does.ContainKey(finding), "the test's table gives every finding a level");
            Assert.That(lines.Select(line => line.Level), Is.EqualTo(new[] { Levels.GetValueOrDefault(finding) }));
        });
    }

    /// <summary>
    /// A still that failed is told by its cause, each in words and at a level of its own, so a camera another process
    /// holds is never taken for a broken one.
    /// </summary>
    [TestCaseSource(nameof(AllCauses))]
    public void AFailedStill_IsToldByItsCause(CameraCause cause)
    {
        var lines = LinesOf(FailedStill(new CaptureFailedException(cause)));

        Assert.That(Causes, Does.ContainKey(cause), "the test's table gives every cause a line");
        var (level, message) = Causes[cause];
        Assert.That(lines, Is.EqualTo(new[] { (level, MessageText.Template(message)) }));
    }

    /// <summary>
    /// A picture whose own time can't be right is told as just that, never as a torn picture, which would send
    /// somebody to look at the camera's cable.
    /// </summary>
    [Test]
    public void APictureWithNoRightTime_IsToldByItsTime()
    {
        var lines = LinesOf(FailedStill(new CaptureFailedException(CameraCause.TimeInvalid)));

        const string words = """
            A still failed: the camera gave a picture whose own time is missing or can't be right, so nobody can say
            when it was taken.
            """;
        Assert.That(lines, Is.EqualTo(new[] { (LogLevel.Warning, words) }));
    }

    /// <summary>A failed still that brought no failure is told so, never by a cause nobody named.</summary>
    [Test]
    public void AFailedStill_WithNoFailure_NamesNoCause()
    {
        var lines = LinesOf(new CameraNote(DevicePart.CameraModule, CameraFinding.StillFailed));

        Assert.That(lines, Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Template(CameraMessage.StillFailed)) }));
    }

    /// <summary>
    /// The photo of a camera that has cooled down is told as the camera's own, so nobody who finds the line looks for
    /// that photo or for who asked for it.
    /// </summary>
    [Test]
    public void TheCoolingPhoto_IsToldAsTheCamerasOwn()
    {
        var lines = LinesOf(new CameraNote(DevicePart.CameraModule, CameraFinding.CoolingPhotoTaken));

        const string words = """
            The camera was stopped, too hot or with nobody able to tell how warm it was. It has rested, so it took one
            picture by itself to read that. Nobody gets that picture.
            """;
        Assert.That(lines, Is.EqualTo(new[] { (LogLevel.Information, words) }));
    }

    /// <summary>
    /// A round of the heat's watch that broke is told in words that say the watch goes on and that this comes once, and
    /// with what broke it.
    /// </summary>
    [Test]
    public void ARoundThatBroke_IsToldWithWhatBrokeIt()
    {
        var broke = new CaptureFailedException(CameraCause.ReadFailed, null, new IOException("the look broke"));
        var lines = LinesOf(new CameraNote(DevicePart.CameraModule, CameraFinding.RoundBroke, broke));

        const string words = """
            A look at the camera's power, one of those that watch its heat every 10 seconds, broke, so nobody knows what
            it found. The next one comes all the same. This is said once, until a look has ended well.
            """;
        Assert.That(lines.Select(line => line.Level), Is.EqualTo(new[] { LogLevel.Warning }));
        Assert.That(lines.Single().Text, Does.StartWith(words).And.Contains("the look broke"));
    }

    /// <summary>
    /// An opening says when it began, and how long its first picture and its light took, or didn't come.
    /// </summary>
    [TestCase(1.784, 3.3, "Its first picture came after 1.78 s, and its light had settled after 3.30 s.")]
    [TestCase(1.784, null, "Its first picture came after 1.78 s, and it closed before its light had settled.")]
    [TestCase(null, null, "It closed before its first picture came.")]
    public void AnOpening_IsToldWithItsTimes(double? first, double? settled, string rest)
    {
        var began = new DateTimeOffset(2027, 1, 1, 15, 4, 5, 250, TimeSpan.FromHours(2));
        var opening = new CameraOpening(began, InSeconds(first), InSeconds(settled));

        var lines = LinesOf(new CameraNote(DevicePart.CameraModule, CameraFinding.Opened) { Opening = opening });

        Assert.That(lines.Select(line => line.Text.ReplaceLineEndings(" ")),
            Is.EqualTo(new[] { $"The camera began to open at 2027-01-01T13:04:05.250Z. {rest}" }));

        static TimeSpan? InSeconds(double? time) => time is { } seconds ? TimeSpan.FromSeconds(seconds) : null;
    }

    /// <summary>What the camera's program said follows the failed still's own words, on one clean line.</summary>
    [Test]
    public void WhatTheProgramSaid_IsOnTheLine_Cleaned()
    {
        var lines = LinesOf(FailedStill(new CaptureFailedException(CameraCause.ExitFailed, "no camera\nis fitted")));

        Assert.That(lines.Select(line => line.Text),
            Is.EqualTo(new[]
            {
                $"{MessageText.Template(CameraMessage.StillExitFailed)} The failure: no camera is fitted"
            }));
    }

    /// <summary>A program that said a lot before its error has the error on the line, not the chatter.</summary>
    [Test]
    public void AProgramThatSaidALot_HasItsLastWordsOnTheLine()
    {
        const string error = "ERROR: *** no cameras available ***";
        var said = $"{string.Concat(Enumerable.Repeat("INFO: starting up\n", 60))}{error}\n";

        var lines = LinesOf(FailedStill(new CaptureFailedException(CameraCause.ExitFailed, said)));

        Assert.That(lines.Select(line => line.Text), Has.One.EndsWith(error));
    }

    /// <summary>A program that couldn't start said nothing, so the failure underneath is on the line instead.</summary>
    [Test]
    public void AFailureUnderneath_IsOnTheLine_WhenTheProgramSaidNothing()
    {
        var underneath = new IOException("no such\nfile");
        var lines = LinesOf(FailedStill(new CaptureFailedException(CameraCause.StartFailed, null, underneath)));

        Assert.That(lines.Select(line => line.Text),
            Is.EqualTo(new[]
            {
                $"{MessageText.Template(CameraMessage.StillStartFailed)} The failure: IOException: no such file"
            }));
    }

    /// <summary>
    /// A still that couldn't be read says its program is gone, with the failure nobody foresaw on the same line.
    /// </summary>
    [Test]
    public void AStillThatCouldntBeRead_SaysItsProgramIsGone_AndWhy()
    {
        var unforeseen = new NotSupportedException("no such read");
        var lines = LinesOf(FailedStill(new CaptureFailedException(CameraCause.ReadFailed, null, unforeseen)));

        const string words =
            "A still failed: something went wrong while it was read. The program that takes it is gone.";
        Assert.That(lines,
            Is.EqualTo(new[] { (LogLevel.Warning, $"{words} The failure: NotSupportedException: no such read") }));
    }

    /// <summary>
    /// A still whose program couldn't be ended says how long stills are surely refused, and promises no trial, since
    /// one that fails at the start is owed none.
    /// </summary>
    [Test]
    public void AProgramThatCouldntBeEnded_IsToldWithHowLongStillsAreRefused()
    {
        var lines = LinesOf(FailedStill(new CaptureFailedException(CameraCause.Unreapable)));

        const string words = """
            A still failed: the program that takes it couldn't be ended, so it may still hold the camera. Every still is
            refused at least until it is gone.
            """;
        Assert.That(lines, Is.EqualTo(new[] { (LogLevel.Error, words) }));
    }

    /// <summary>
    /// A camera that stays on with no program there has a line of its own, apart from a program that couldn't be ended,
    /// and it says what ends the wait.
    /// </summary>
    [Test]
    public void ACameraThatStaysOn_IsToldInItsOwnWords()
    {
        var lines = LinesOf(new CameraNote(DevicePart.CameraModule, CameraFinding.StaysOn));

        const string words = """
            The camera stays switched on, though its program is gone. Every picture is refused until it is seen off and
            a trial picture has come back.
            """;
        Assert.That(lines, Is.EqualTo(new[] { (LogLevel.Error, words) }));
    }

    /// <summary>
    /// A lost open camera is told as that, never as a still that failed, with the code of its cause and what came with
    /// it. One whose program may still hold the camera is an error, as such a still is.
    /// </summary>
    [TestCase(CameraCause.TimedOut, "timed_out", LogLevel.Warning)]
    [TestCase(CameraCause.Unreapable, "unreapable", LogLevel.Error)]
    public void ALostCamera_IsToldWithItsCause(CameraCause cause, string code, LogLevel level)
    {
        var lost = new CaptureFailedException(cause, "it went\nsilent");
        var lines = LinesOf(new CameraNote(DevicePart.CameraModule, CameraFinding.CameraLost, lost));

        const string rest = "Every picture is refused until the camera has proved itself again.";
        Assert.That(lines, Is.EqualTo(new[]
        {
            (level, $"The open camera is lost: {code}. {rest} The failure: it went silent")
        }));
    }

    /// <summary>A sensor time outside its call is written in UTC, whatever offset it came with.</summary>
    [Test]
    public void ASensorTimeOutsideItsCall_IsWrittenInUtc()
    {
        var sensorTime = new DateTimeOffset(2026, 12, 22, 23, 15, 4, 250, TimeSpan.FromHours(2));

        var lines = LinesOf(new CameraNote(DevicePart.CameraModule, CameraFinding.SensorTimeOutsideCall,
            SensorTimeUtc: sensorTime));

        Assert.That(lines.Select(line => line.Text), Has.One.Contains("2026-12-22T21:15:04.250Z"));
    }

    /// <summary>The note a still that failed this way brings.</summary>
    private static CameraNote FailedStill(CaptureFailedException failure) =>
        new(DevicePart.CameraModule, CameraFinding.StillFailed, failure);

    /// <summary>The lines a fresh log writes for this one note.</summary>
    private static IReadOnlyList<(LogLevel Level, string Text)> LinesOf(CameraNote note)
    {
        var logger = new RecordingLogger<CameraLog>();
        new CameraLog(logger).Write(note);
        return logger.Lines;
    }
}
