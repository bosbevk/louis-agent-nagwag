using System.Diagnostics;
using System.Net;
using System.Runtime.Versioning;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Stops;

namespace Nagwag.Devices.Service.IntegrationTests.Hosting;

/// <summary>
/// A device program run as a real process, whose log nobody reads until the test asks for it. It is killed when the
/// test is done with it.
/// </summary>
internal sealed class ServiceProgram : IAsyncDisposable
{
    /// <summary>What a test hears when the port is taken before its program starts.</summary>
    public const string AlreadyAnswered =
        "Something already answers on port 5100, such as another copy of the service. Close it and run this again.";

    /// <summary>How long the program may take to start, and a killed one to go.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>How long one request may go without an answer.</summary>
    private static readonly TimeSpan RequestDeadline = TimeSpan.FromSeconds(10);

    /// <summary>
    /// An area, both pretend drivers and the pretend head, so a real driver left in the environment never reaches the
    /// board's own parts, nor a head left out changes what the program is.
    /// </summary>
    private static readonly string[] EveryStart =
    [
        "--Device:Area=front-yard", "--Composition:Camera=Pretend", "--Composition:Presence=Pretend",
        "--Composition:Head=Pretend"
    ];

    private readonly HttpClient _client = ClientOfThePort();
    private readonly Lock _gate = new();
    private readonly List<string> _lines = [];
    private readonly Process _program;

    /// <summary>A program about to start.</summary>
    private ServiceProgram(ProcessStartInfo start)
    {
        _program = new Process { StartInfo = start };
        _program.OutputDataReceived += OnLineWritten;
        _program.ErrorDataReceived += OnLineWritten;
    }

    /// <summary>What the program ended with.</summary>
    public int ExitCode => _program.ExitCode;

    /// <summary>The lines read so far, from both its outputs, each output's own in the order it wrote them.</summary>
    public IReadOnlyList<string> Lines
    {
        get
        {
            lock (_gate)
                return [.. _lines];
        }
    }

    /// <summary>
    /// Starts the program built beside the tests, with these arguments first, and waits until it lets requests in. It
    /// starts nothing when something already answers on the port.
    /// </summary>
    public static async Task<ServiceProgram> StartAsync(Type inTheProgram, params string[] args)
    {
        // Any answer on the port is taken for this program's own from here on, so nobody else may be giving one.
        using (var beforehand = ClientOfThePort())
            Assert.That(await StatusOfAsync(beforehand, "start"), Is.Null, AlreadyAnswered);

        var path = inTheProgram.Assembly.Location;
        var start = new ProcessStartInfo("dotnet", [path, .. args, .. EveryStart])
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            WorkingDirectory = Path.GetDirectoryName(path)!
        };
        StopMoment.Prepare(start);

        var program = new ServiceProgram(start);
        program._program.Start();
        try
        {
            await program.WaitUntilItServesAsync();
            return program;
        }
        catch
        {
            await program.DisposeAsync();
            throw;
        }
    }

    /// <summary>Reads both outputs from here on, what already waits in them first.</summary>
    public void Read()
    {
        _program.BeginOutputReadLine();
        _program.BeginErrorReadLine();
    }

    /// <summary>
    /// Asks for this path so many times, one after the other, and says how many were answered before one wasn't.
    /// </summary>
    public async Task<int> AskAsync(string path, int times)
    {
        for (var answered = 0; answered < times; answered++)
            if (await StatusOfAsync(_client, path) is null)
                return answered;

        return times;
    }

    /// <summary>Asks for this path until some line read holds these words, and says whether one came in time.</summary>
    public async Task<bool> AskUntilReadAsync(string path, string words)
    {
        var patience = Stopwatch.StartNew();
        while (!Lines.Any(line => line.Contains(words, StringComparison.Ordinal)))
        {
            if (patience.Elapsed > RequestDeadline)
                return false;

            await AskAsync(path, 1);
            await Task.Delay(TimeSpan.FromMilliseconds(50));
        }

        return true;
    }

    /// <summary>Presses a stop key for the program, and says whether it ended within this bound.</summary>
    public async Task<bool> StopAsync(TimeSpan bound)
    {
        await StopMoment.PressAsync(_program);
        return await EndsWithinAsync(bound);
    }

    /// <summary>Closes the program's window, and says whether it ended within this bound.</summary>
    [UnsupportedOSPlatform("windows")]
    public async Task<bool> CloseWindowAsync(TimeSpan bound)
    {
        await StopMoment.CloseWindowAsync(_program);
        return await EndsWithinAsync(bound);
    }

    /// <summary>Whether the program ends by itself within this bound.</summary>
    private async Task<bool> EndsWithinAsync(TimeSpan bound)
    {
        using var patience = new CancellationTokenSource(bound);
        try
        {
            // Once its outputs are being read, this waits for their last lines too.
            await _program.WaitForExitAsync(patience.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>Kills the program if it still runs, and waits until it is gone, so its port is free again.</summary>
    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        if (!_program.HasExited)
            _program.Kill(entireProcessTree: true);

        // Only the program's own end is waited for, bounded, never the end of an output nobody reads.
        await Task.Run(() => _program.WaitForExit(Patience));
        _program.Dispose();
    }

    /// <summary>Waits until the start's gate is open, or fails when the program ended or never got that far.</summary>
    private async Task WaitUntilItServesAsync()
    {
        var patience = Stopwatch.StartNew();
        while (await StatusOfAsync(_client, "start") is null or HttpStatusCode.ServiceUnavailable)
        {
            Assert.That(_program.HasExited, Is.False, "The program ended as it started.");
            Assert.That(patience.Elapsed, Is.LessThan(Patience), "The program never let a request in.");
            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }
    }

    /// <summary>A client that asks whatever listens on the service's port.</summary>
    private static HttpClient ClientOfThePort() => new()
    {
        BaseAddress = new Uri("http://127.0.0.1:5100/"),
        Timeout = RequestDeadline
    };

    /// <summary>What this path was answered with, or nothing when no answer came.</summary>
    private static async Task<HttpStatusCode?> StatusOfAsync(HttpClient client, string path)
    {
        try
        {
            using var reply = await client.GetAsync(path);
            return reply.StatusCode;
        }
        catch (Exception failure) when (failure is HttpRequestException or OperationCanceledException)
        {
            return null;
        }
    }

    /// <summary>Keeps a line one of the outputs wrote; an output that ends says so with none.</summary>
    private void OnLineWritten(object sender, DataReceivedEventArgs written)
    {
        if (written.Data is not { } line)
            return;

        lock (_gate)
            _lines.Add(line);
    }
}
