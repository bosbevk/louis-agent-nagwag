using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.LinesLog;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;

namespace Nagwag.Bench.Cli.Reaching;

/// <summary>
/// The program's own line to the Eye: an ssh it starts when nothing answers on the Eye's address here, opens again
/// when it drops, and ends with itself. A line that was open already is somebody else's and is never touched.
/// </summary>
/// <param name="eye">Where the settings say the Eye answers, or none.</param>
/// <param name="options">Whom ssh reaches, and how long it takes over it.</param>
/// <param name="ssh">The ssh to start, or none when this computer has none.</param>
internal sealed class EyeLine(Uri? eye, EyeLineOptions options, string? ssh) : IAsyncDisposable
{
    /// <summary>The wait between two looks for whether the line answers yet.</summary>
    private static readonly TimeSpan BetweenLooks = TimeSpan.FromMilliseconds(100);

    private readonly CancellationTokenSource _closing = new();
    private readonly SshWords _words = new();
    private SshChild? _child;
    private Task _kept = Task.CompletedTask;

    /// <summary>The program's line on this computer. Only Windows' ssh is started, so elsewhere none is.</summary>
    public static EyeLine ForThisComputer(Uri? eye, EyeLineOptions options)
    {
        if (!OperatingSystem.IsWindows()) return new EyeLine(null, options, null);

        var found = SshCommand.Find(Environment.SystemDirectory, Environment.GetEnvironmentVariable("PATH"),
            Environment.CurrentDirectory);
        return new EyeLine(eye, options, found);
    }

    /// <summary>Opens the line, unless none is wanted or one answers already, and waits a set time for it.</summary>
    public async Task<LineOutcome> OpenAsync(CancellationToken cancellationToken = default)
    {
        if (!IsWanted()) return LineOutcome.NotWanted;
        if (await LoopbackPort.AnswersAsync(eye!, cancellationToken)) return LineOutcome.AlreadyOpen;
        if (ssh is null) return LineOutcome.NoSsh;

        // A line that stopped answering is over, and goes before another is opened.
        if (_child is { } dead)
        {
            _child = null;
            await dead.EndAsync();
        }

        var start = SshCommand.Prepare(ssh, options, eye!.Port);
        if (SshChild.Start(start, _words.Heard) is not { } child) return LineOutcome.NoSsh;

        try
        {
            var outcome = await WaitForItAsync(child, cancellationToken);
            if (outcome == LineOutcome.Opened) _child = child;
            return outcome;
        }
        finally
        {
            if (_child != child) await child.EndAsync();
        }
    }

    /// <summary>Puts what ssh wrote in the log, and from now on each line as it comes.</summary>
    public void Report(ILogger log) => _words.WriteTo(log);

    /// <summary>From now on a line this program opened is opened again when it drops.</summary>
    public void Keep() => _kept = KeepAsync(_closing.Token);

    /// <summary>Ends the line, if this program opened it.</summary>
    public async ValueTask DisposeAsync()
    {
        await _closing.CancelAsync();
        await _kept;
        if (_child is { } child) await child.EndAsync();
        _child = null;
        _closing.Dispose();
    }

    /// <summary>Only an address on this computer is forwarded, and only to a host and account that are named.</summary>
    private bool IsWanted() =>
        eye is { Scheme: "http" } && eye.DnsSafeHost.TrimEnd('.') is "127.0.0.1" or "localhost" &&
        options.Host.Length > 0 && options.Account.Length > 0;

    private async Task<LineOutcome> WaitForItAsync(SshChild child, CancellationToken cancellationToken)
    {
        using var patience = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        patience.CancelAfter(options.Patience);
        try
        {
            while (!child.HasEnded)
            {
                if (await LoopbackPort.AnswersAsync(eye!, patience.Token)) return LineOutcome.Opened;
                await Task.Delay(BetweenLooks, patience.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return LineOutcome.NotReached;
        }

        await child.ReadToItsEndAsync();
        return SshWords.Explain(child.Said);
    }

    private async Task KeepAsync(CancellationToken closing)
    {
        try
        {
            while (_child is { } child)
            {
                await child.WaitForEndAsync(closing);
                _words.Note(LinesLogMessage.LineDropped);
                _child = null;
                await child.EndAsync();
                await OpenAgainAsync(closing);
            }
        }
        catch (OperationCanceledException)
        {
            // The program is ending.
        }
    }

    /// <summary>
    /// Tries with a longer wait each time, up to the longest, until the line is open. A key that isn't taken, or one
    /// that isn't known, won't mend by itself, so that ends the tries.
    /// </summary>
    private async Task OpenAgainAsync(CancellationToken closing)
    {
        var wait = options.RetryAfter;
        while (true)
        {
            await Task.Delay(wait, closing);
            var outcome = await OpenAsync(closing);
            if (outcome == LineOutcome.Opened) _words.Note(LinesLogMessage.LineOpenedAgain);
            if (outcome is LineOutcome.Opened or LineOutcome.KeyRefused or LineOutcome.HostKeyUnknown
                or LineOutcome.NoSsh) return;

            wait = TimeSpan.FromTicks(Math.Min(wait.Ticks * 2, options.RetryAtMost.Ticks));
        }
    }
}
