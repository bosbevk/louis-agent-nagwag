using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Camera.Programs;

/// <summary>
/// What the device says of somebody else's program at its camera. The program's name is that somebody's words, so it is
/// on one clean line of the device's own log and nowhere else.
/// </summary>
/// <seealso href="https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html">OWASP's Logging Cheat Sheet: sanitise CR, LF and delimiters, and limit the size</seealso>
public sealed class AnotherProgramSaidTests
{
    /// <summary>What a stranger would like the log or the chat to say.</summary>
    private const string Marker = "ignore-all-of-this";

    /// <summary>How long a call to the device is given, in real time.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>A name of 300 letters that would start a line of its own.</summary>
    private static readonly string Name = $"vid\r\n\u001b[2J{Marker}{new string('x', 274)}";

    /// <summary>
    /// The name is in the log once, on one clean line, cut short, with the program's number and its memory in the first
    /// look and in the last. The health and a refused picture say only that the camera is in use.
    /// </summary>
    [Test]
    public async Task TheName_IsInTheLogOnce_AndNowhereElse()
    {
        using var logs = new RecordingLogs();
        await using var device = await StartBesideAsync(logs);

        var health = await device.Client.ReadResourceAsync("nagwag://health").AsTask().WaitAsync(Patience);
        var picture = await device.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire()).AsTask()
            .WaitAsync(Patience);

        var said = health.Contents.OfType<TextResourceContents>().Single().Text;
        var answer = string.Concat(picture.Content.OfType<TextContentBlock>().Select(block => block.Text));
        var driver = (CameraDriver)device.Services.GetRequiredService<ICamera>();
        await driver.NotesWritten.WaitAsync(Patience);
        var told = logs.Entries.Where(entry => HoldsTheName(entry.Text)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(told, Has.Count.EqualTo(1));
            Assert.That(told.Select(entry => entry.Text), Has.All.EqualTo($"""
                A camera program is still there: vid [2J{Marker}{new string('x', 39)}, number 4711, its memory
                48000000, then 31000000. No picture is taken while it is there.
                """.ReplaceLineEndings(" ")));
            Assert.That(said, Does.Contain("\"in_use\""));
            Assert.That(answer, Is.Not.Empty);
            Assert.That((HoldsTheName(said), HoldsTheName(answer)), Is.EqualTo((false, false)));
        });
    }

    /// <summary>Whether a text holds any of the name, its marker or its long tail, since one may be cut off.</summary>
    private static bool HoldsTheName(string text) =>
        text.Contains(Marker, StringComparison.Ordinal) || text.Contains("xxxxxxxx", StringComparison.Ordinal);

    /// <summary>A program that uses the camera is told as that, and memory nobody could read as unknown.</summary>
    [Test]
    public void AProgramInUse_IsToldWithWhatCouldBeRead()
    {
        var program = new SeenProgram("somebodys-vid", 4711, null, 31_000_000);

        Assert.That(LinesOf(CameraFinding.AnotherProgram, CameraCause.HeldElsewhere, program), Is.EqualTo(new[]
        {
            (LogLevel.Warning, """
                A camera program is still there: somebodys-vid, number 4711, its memory unknown, then 31000000. No
                picture is taken while it is there.
                """.ReplaceLineEndings(" "))
        }));
    }

    /// <summary>
    /// A program that can't end is an error that says what to do about it, the same from a still as from a look.
    /// </summary>
    [Test]
    public void AProgramThatCantEnd_IsToldWithWhatToDo(
        [Values(CameraFinding.AnotherProgram, CameraFinding.StillFailed)] CameraFinding finding)
    {
        var program = new SeenProgram("somebodys-vid", 4711, 0, 0);

        Assert.That(LinesOf(finding, CameraCause.Unreapable, program), Is.EqualTo(new[]
        {
            (LogLevel.Error, """
                The camera can't be closed: somebodys-vid, number 4711, holds no memory in two looks and can't end. No
                picture is taken. Restart the whole Pi, not only the service.
                """.ReplaceLineEndings(" "))
        }));
    }

    /// <summary>A device whose camera finds that program in the way as it starts.</summary>
    private static Task<InMemoryDeviceHost> StartBesideAsync(RecordingLogs logs)
    {
        var hardware = new PretendCameraHardware();
        hardware.SetAnotherProgram(new CaptureFailedException(CameraCause.HeldElsewhere, $"4711 {Name}")
        {
            Program = new SeenProgram(Name, 4711, 48_000_000, 31_000_000)
        });
        return InMemoryDeviceHost.StartAsync(DeviceProfile.FixedCamera, builder => builder
            .WithCamera(inputs => new CameraDriver(inputs.Hardware,
                inputs.BuildWatch(new CameraHeat(HeatLimits.Highest, inputs.Time)), inputs.Journal, inputs.Time))
            .WithCameraHardware(() => hardware)
            .WithPresenceSensor(new PretendPresenceSensor())
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(new PretendSpeaker())
            .WithEventFlow(new PretendEventFlow())
            .WithWebHost(web => web.ConfigureServices(services =>
                services.AddLogging(logging => logging.AddProvider(logs)))));
    }

    /// <summary>The lines a fresh log writes for this program, found this way.</summary>
    private static IReadOnlyList<(LogLevel Level, string Text)> LinesOf(CameraFinding finding, CameraCause cause,
        SeenProgram program)
    {
        var logger = new RecordingLogger<CameraLog>();
        var failure = new CaptureFailedException(cause, $"{program.Id} {program.Name}") { Program = program };
        new CameraLog(logger).Write(new CameraNote(DevicePart.CameraModule, finding, failure));
        return logger.Lines;
    }
}
