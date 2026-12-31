using System.Diagnostics;
using System.Globalization;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Feed;

/// <summary>
/// The camera's sensor counts from the board's start, and the open camera takes .NET's own steady count to begin there
/// too. If it didn't, every picture would carry a wrong time.
/// </summary>
[Category("Integration")]
public sealed class BoardsCountTests
{
    /// <summary>
    /// The steady count and the time the board says it has been up are the same moment, to within a second.
    /// </summary>
    [Test]
    public void TheSteadyCount_BeginsAtTheBoardsStart()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Ignore("Only Linux says how long it has been up in the file this test reads, so this runs there.");
            return;
        }

        string up = File.ReadAllText("/proc/uptime").Split(' ')[0];
        var counted = Stopwatch.GetElapsedTime(0);

        Assert.That(counted.TotalSeconds,
            Is.EqualTo(double.Parse(up, CultureInfo.InvariantCulture)).Within(1.0));
    }
}
