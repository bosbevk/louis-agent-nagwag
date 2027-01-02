using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Finding;
using Nagwag.Bench.Cli.Messages.Finding.Holes;
using Nagwag.Bench.Cli.Reaching.Waiting;
using Nagwag.Packs.Watch;

namespace Nagwag.Bench.Cli.Warming.Waiting;

/// <summary>
/// Holds the chat back until the person finder can look, so the first visitor is found too. The person reads a row
/// meanwhile, and leaves with Ctrl+C or by typing exit.
/// </summary>
/// <param name="screen">Where the row goes.</param>
/// <param name="canRedraw">Whether the row can be taken away again. A file keeps it.</param>
/// <param name="exit">Hears whether the person typed exit.</param>
internal sealed class FinderWait(TextWriter screen, bool canRedraw, TypedExit exit)
{
    /// <summary>How often the keyboard is looked at.</summary>
    private static readonly TimeSpan LookAtKeys = TimeSpan.FromMilliseconds(50);

    /// <summary>The same at this program's own console.</summary>
    public static async Task<FinderStart> AtConsoleAsync(PersonFinder finder, WatchPack pack, ILogger log)
    {
        using var key = new StopKey();
        var wait = new FinderWait(Console.Out, !Console.IsOutputRedirected, TypedExit.AtConsole());
        return await wait.ForAsync(finder, pack, log, key.Pressed);
    }

    /// <summary>Starts the finder and waits for it, where this pack looks at photos by itself.</summary>
    public async Task<FinderStart> ForAsync(PersonFinder finder, WatchPack pack, ILogger log, CancellationToken stop)
    {
        if (!PersonFinder.IsNeededBy(pack)) return FinderStart.NotNeeded;

        var holes = new FinderRowHoles(MessageText.Format(FinderUserText.Row),
            MessageText.Format(FinderUserText.Starting));
        var row = MessageText.Format(FinderUserText.WaitingRow, holes);
        screen.Write(row);
        using var left = CancellationTokenSource.CreateLinkedTokenSource(stop);
        try
        {
            var starting = finder.StartAsync(log, left.Token);
            while (await Task.WhenAny(starting, Task.Delay(LookAtKeys, left.Token)) != starting)
            {
                if (exit.WasTyped()) await left.CancelAsync();
                left.Token.ThrowIfCancellationRequested();
            }

            return await starting ? FinderStart.Works : FinderStart.NotWorking;
        }
        catch (OperationCanceledException) when (left.IsCancellationRequested)
        {
            return FinderStart.Left;
        }
        finally
        {
            // The table the chat opens with has the same row, with how it ended.
            if (canRedraw) screen.Write($"\r{new string(' ', row.Length)}\r");
            else screen.WriteLine();
        }
    }
}
