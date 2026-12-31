using System.IO.Pipelines;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;

namespace Nagwag.Devices.Service.Tests.Hosting.Qualification;

/// <summary>A still's program that is no process: it gives its picture and ends when the test says so.</summary>
internal sealed class TimedStill : ICameraChild
{
    /// <summary>The exit code of a program that was killed.</summary>
    private const int KilledExit = 137;

    private readonly Pipe _output = new();
    private readonly TaskCompletionSource<int> _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile bool _isKilled;

    /// <summary>A program that has just started.</summary>
    public TimedStill() => Output = _output.Reader.AsStream();

    /// <inheritdoc />
    public Stream Output { get; }

    /// <inheritdoc />
    public Stream Errors => Stream.Null;

    /// <inheritdoc />
    public bool HasExited => _exit.Task.IsCompleted;

    /// <inheritdoc />
    public int ExitCode => _exit.Task.Result;

    /// <summary>
    /// Gives the smallest picture that counts as whole, which says that the camera is cool, and ends well, unless it
    /// was ended before.
    /// </summary>
    public Task FinishAsync()
    {
        int filling = RpicamLimits.Provisional.SmallestJpegBytes - 4;
        return FinishAsync([0xFF, 0xD8, .. new byte[filling], 0xFF, 0xD9]);
    }

    /// <summary>Gives this picture, says that the camera is cool, and ends well, unless it was ended before.</summary>
    public async Task FinishAsync(byte[] picture)
    {
        Assert.That(HasExited, Is.False, "the program was ended before it could give its picture");
        await _output.Writer.WriteAsync((byte[])[.. picture, .. "SensorTemperature=40.000000\n"u8]);
        End(exitCode: 0);
    }

    /// <inheritdoc />
    public Task WaitForExitAsync(CancellationToken cancellationToken) => _exit.Task.WaitAsync(cancellationToken);

    /// <inheritdoc />
    public void Kill()
    {
        _isKilled = true;
        if (!LingersOnceKilled) End(KilledExit);
    }

    /// <summary>Whether it stays on for a while once it is killed, as one the kernel still holds does.</summary>
    public bool LingersOnceKilled { get; set; }

    /// <summary>Whether it was killed, though it may not be gone yet.</summary>
    public bool IsKilled => _isKilled;

    /// <summary>Has a killed program that stayed on go after all.</summary>
    public void GoAtLast() => End(KilledExit);

    /// <inheritdoc />
    public void Dispose() => Output.Dispose();

    /// <summary>Ends the program with this code, unless it has ended already.</summary>
    private void End(int exitCode)
    {
        _output.Writer.Complete();
        _exit.TrySetResult(exitCode);
    }
}
