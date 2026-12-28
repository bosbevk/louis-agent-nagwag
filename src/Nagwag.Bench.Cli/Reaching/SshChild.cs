using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;

namespace Nagwag.Bench.Cli.Reaching;

/// <summary>One ssh this program started. Nothing it didn't start is ever ended here.</summary>
internal sealed class SshChild
{
    /// <summary>How long its end, and the last of what it wrote, are waited for.</summary>
    private static readonly TimeSpan LastWait = TimeSpan.FromSeconds(2);

    /// <summary>The most of its latest lines kept, for telling why it gave up.</summary>
    private const int KeptLines = 20;

    private readonly Process _process;
    private readonly ConcurrentQueue<string> _said = new();

    private SshChild(Process process) => _process = process;

    /// <summary>Whether it has ended.</summary>
    public bool HasEnded => _process.HasExited;

    /// <summary>The latest of what it wrote to its error stream.</summary>
    public IReadOnlyCollection<string> Said => _said;

    /// <summary>Starts it, and hands on each line it writes; none when the system won't start it.</summary>
    public static SshChild? Start(ProcessStartInfo start, Action<string> heard)
    {
        var process = new Process { StartInfo = start };
        var child = new SshChild(process);
        process.ErrorDataReceived += (_, written) => child.Keep(written.Data, heard);
        try
        {
            process.Start();
        }
        catch (Win32Exception)
        {
            process.Dispose();
            return null;
        }

        process.StandardInput.Close();
        process.BeginErrorReadLine();
        // Read so that it never stands still on a full pipe, and dropped.
        process.BeginOutputReadLine();
        return child;
    }

    /// <summary>Waits until it ends by itself.</summary>
    public Task WaitForEndAsync(CancellationToken cancellationToken) => _process.WaitForExitAsync(cancellationToken);

    /// <summary>Waits a moment for the last of what an ended ssh wrote.</summary>
    public async Task ReadToItsEndAsync()
    {
        using var patience = new CancellationTokenSource(LastWait);
        try
        {
            await _process.WaitForExitAsync(patience.Token);
        }
        catch (OperationCanceledException)
        {
            // Something it started still holds its pipe.
        }
    }

    /// <summary>Ends it, when it still runs, and lets it go.</summary>
    public async Task EndAsync()
    {
        try
        {
            if (!_process.HasExited) _process.Kill(entireProcessTree: true);
        }
        catch (Exception gone) when (gone is InvalidOperationException or Win32Exception or AggregateException)
        {
            // It ended just now, or the system won't end it; its job ends it with the program.
        }

        await ReadToItsEndAsync();
        _process.Dispose();
    }

    private void Keep(string? line, Action<string> heard)
    {
        if (string.IsNullOrWhiteSpace(line)) return;

        _said.Enqueue(line);
        while (_said.Count > KeptLines && _said.TryDequeue(out _))
        {
        }

        heard(line);
    }
}
