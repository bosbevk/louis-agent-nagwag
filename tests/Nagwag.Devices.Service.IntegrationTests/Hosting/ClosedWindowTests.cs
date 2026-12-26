using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.IntegrationTests.Hosting;

/// <summary>
/// The device service as a real process whose window is closed, or whose SSH line is lost: it stops in good order and
/// ends with a clean exit code, and never by the signal itself.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class ClosedWindowTests
{
    /// <summary>What .NET says once the program is asked to stop.</summary>
    private const string Stopping = "Application is shutting down...";

    /// <summary>How long the program may take to end, well past the ten seconds its own stop is given.</summary>
    private static readonly TimeSpan StopBound = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The service, once it lets requests in and is then told that its window was closed, ends by itself with exit code
    /// 0 and says that it is shutting down.
    /// </summary>
    [Test]
    public async Task AClosedWindow_StopsTheServiceInGoodOrder()
    {
        // Ignoring ends the test already; the return tells the compiler so.
        if (OperatingSystem.IsWindows())
        {
            Assert.Ignore("Windows ends a program whose window closes, whatever it answers, so this runs elsewhere.");
            return;
        }

        // A stop during the start is a failed start, with another exit code, so the window closes only after it.
        await using var service = await ServiceProgram.StartAsync(typeof(DeviceHost));
        service.Read();

        var hasEnded = await service.CloseWindowAsync(StopBound);

        var written = string.Join(Environment.NewLine, service.Lines);
        Assert.That(hasEnded, Is.True, written);
        Assert.Multiple(() =>
        {
            Assert.That(service.ExitCode, Is.Zero, written);
            Assert.That(written, Does.Contain(Stopping));
        });
    }
}
