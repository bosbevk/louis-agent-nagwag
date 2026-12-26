using Nagwag.Devices.Service.FailingHost;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.IntegrationTests.Hosting;

/// <summary>
/// The service as a real process whose log nobody reads: it still answers every request and still stops, and once
/// somebody reads again the log says how many lines it dropped.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class LogNobodyReadsTests
{
    /// <summary>
    /// Requests enough to fill the log's queue of 2,500 lines and the pipe behind it several times over, since each
    /// one writes lines of its own.
    /// </summary>
    private const int Many = 3000;

    /// <summary>The path the many requests ask for, which nothing serves, so only the log's own work is done.</summary>
    private const string Flood = "flood";

    /// <summary>The path asked for once somebody reads the log again.</summary>
    private const string Afterwards = "afterwards";

    /// <summary>What .NET says of the lines it dropped, after their number.</summary>
    private const string Dropped = " message(s) dropped because of queue size limit. Increase the queue size";

    /// <summary>What .NET says once the program has started.</summary>
    private const string Started = "Application started. Press Ctrl+C to shut down.";

    /// <summary>What .NET says once the program is asked to stop.</summary>
    private const string Stopping = "Application is shutting down...";

    /// <summary>Has each request write its lines.</summary>
    private const string EachRequestLogged = "--Logging:LogLevel:Microsoft.AspNetCore=Information";

    /// <summary>
    /// Has every line written to one output, since .NET's word of the dropped ones goes to the errors, and two outputs
    /// have no order between them.
    /// </summary>
    private const string OneOutput = "--Logging:Console:LogToStandardErrorThreshold=Trace";

    /// <summary>How long a program asked to stop may take, well past the ten seconds its own stop is given.</summary>
    private static readonly TimeSpan StopBound = TimeSpan.FromSeconds(30);

    /// <summary>However many lines wait, no request waits for the log.</summary>
    [Test]
    public async Task ALogNobodyReads_HoldsNoRequest()
    {
        await using var service = await ServiceProgram.StartAsync(typeof(DeviceHost), EachRequestLogged);

        var answered = await service.AskAsync(Flood, Many);

        Assert.That(answered, Is.EqualTo(Many), "A request waited for a log nobody reads.");
    }

    /// <summary>
    /// With the log's queue and its pipe both full, a stop still ends the program cleanly, though it writes lines of
    /// its own.
    /// </summary>
    [Test]
    public async Task AStopNobodyReads_StillEndsTheProgram()
    {
        await using var service = await ServiceProgram.StartAsync(typeof(DeviceHost), EachRequestLogged);
        await service.AskAsync(Flood, Many);

        var hasEnded = await service.StopAsync(StopBound);

        Assert.That(hasEnded, Is.True, "The stop waited for a log nobody reads.");
        Assert.That(service.ExitCode, Is.Zero);
    }

    /// <summary>
    /// Once the log is read again, .NET says lines were dropped before it writes the next one, and a normal stop
    /// writes its own line, so a log without that word is whole and one without a stop was cut off.
    /// </summary>
    [Test]
    public async Task ALogReadAgain_SaysItDroppedLines_BeforeTheNextOne()
    {
        await using var service = await ServiceProgram.StartAsync(typeof(DeviceHost), EachRequestLogged, OneOutput);
        await service.AskAsync(Flood, Many);

        service.Read();
        var isSaid = await service.AskUntilReadAsync(Afterwards, Dropped);
        Assert.That(isSaid, Is.True, "The log never said it dropped a line.");
        await service.AskAsync(Afterwards, 1);
        var hasEnded = await service.StopAsync(StopBound);

        Assert.That(hasEnded, Is.True);
        var lines = service.Lines;
        Assert.Multiple(() =>
        {
            Assert.That(IndexOf(lines, Started), Is.InRange(0, IndexOf(lines, Dropped)));
            Assert.That(IndexOf(lines, Dropped), Is.LessThan(IndexOf(lines, Afterwards)));
            Assert.That(IndexOf(lines, Stopping), Is.GreaterThan(IndexOf(lines, Afterwards)));
        });
    }

    /// <summary>The same requests with somebody reading lose no line, so the word means what it says.</summary>
    [Test]
    public async Task ALogSomebodyReads_DropsNothing()
    {
        await using var service = await ServiceProgram.StartAsync(typeof(DeviceHost), EachRequestLogged);
        service.Read();

        await service.AskAsync(Flood, Many);
        var hasEnded = await service.StopAsync(StopBound);

        Assert.That(hasEnded, Is.True);
        var lines = service.Lines;
        Assert.Multiple(() =>
        {
            Assert.That(IndexOf(lines, Dropped), Is.EqualTo(-1));
            Assert.That(lines.Count(line => line.Contains(Flood, StringComparison.Ordinal)), Is.AtLeast(Many));
            Assert.That(IndexOf(lines, Stopping), Is.GreaterThan(0));
        });
    }

    /// <summary>
    /// A driver that can't leave its part stopped ends the program with a failing code, though the host around it
    /// stopped as it should, so whoever runs the program never takes it for a clean stop.
    /// </summary>
    [Test]
    public async Task ADriverThatFailsToStop_EndsTheProgram_WithAFailingExitCode()
    {
        await using var service = await ServiceProgram.StartAsync(typeof(StuckSensor), StuckSensor.Argument);
        service.Read();

        var hasEnded = await service.StopAsync(StopBound);

        Assert.That(hasEnded, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(service.ExitCode, Is.Not.Zero);
            Assert.That(IndexOf(service.Lines, Stopping), Is.Not.EqualTo(-1), "The stop wasn't the one asked for.");
            Assert.That(IndexOf(service.Lines, StuckSensor.Failure), Is.Not.EqualTo(-1));
        });
    }

    /// <summary>Where the first line that holds these words stands, or -1.</summary>
    private static int IndexOf(IReadOnlyList<string> lines, string words) =>
        lines.ToList().FindIndex(line => line.Contains(words, StringComparison.Ordinal));
}
