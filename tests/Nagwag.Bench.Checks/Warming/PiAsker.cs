using System.ComponentModel;
using System.Diagnostics;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;

namespace Nagwag.Bench.Checks.Warming;

/// <summary>Asks the Eye's Pi for its counts, by one short ssh each time. It changes nothing there.</summary>
internal sealed class PiAsker(string ssh, EyeLineOptions eye, string log)
{
    /// <summary>How long one answer may take, less than the wait between two rows.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(8);

    /// <summary>The Pi's counts now, or none when it didn't say them in time.</summary>
    public async Task<PiCounts?> AskAsync(CancellationToken stopping)
    {
        using var patience = CancellationTokenSource.CreateLinkedTokenSource(stopping);
        patience.CancelAfter(Patience);
        using var process = new Process { StartInfo = Prepare() };
        try
        {
            process.Start();
        }
        catch (Win32Exception)
        {
            return null;
        }

        try
        {
            process.StandardInput.Close();
            var printed = await process.StandardOutput.ReadToEndAsync(patience.Token);
            await process.WaitForExitAsync(patience.Token);
            return PiCounts.From(printed);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            stopping.ThrowIfCancellationRequested();
            return null;
        }
    }

    /// <summary>An ssh that can ask nothing and takes no key it doesn't know.</summary>
    private ProcessStartInfo Prepare()
    {
        // What ssh says of a failure goes to the person's own screen.
        var start = new ProcessStartInfo(ssh)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true
        };
        if (OperatingSystem.IsWindows()) start.KillOnParentExit = true;
        string[] words =
        [
            "-T", "-o", "BatchMode=yes", "-o", "StrictHostKeyChecking=yes", "-o", "ConnectTimeout=5",
            $"{eye.Account}@{eye.Host}", PiCounts.Ask(log)
        ];
        foreach (var word in words) start.ArgumentList.Add(word);
        return start;
    }
}
