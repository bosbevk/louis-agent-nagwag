using LouisAgent.Abstractions.Logging;
using LouisAgent.Core.Usage.Records;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Warming;
using Nagwag.Bench.Cli.Messages.Warming.Holes;

namespace Nagwag.Bench.Cli.Warming;

/// <summary>
/// Asks the chosen model something tiny as the chat opens and again from time to time, so it is loaded before anybody
/// comes. It runs beside the chat and says nothing on the screen.
/// </summary>
/// <param name="client">The model's own client, which is let go with this.</param>
/// <param name="request">What it is asked.</param>
/// <param name="every">How long after one ask ends until the next.</param>
/// <param name="clock">The time.</param>
/// <param name="log">Where a failure is written, in one line.</param>
internal sealed class ModelWarmer(IChatClient client, WarmRequest request, TimeSpan every, TimeProvider clock,
    ILogger log) : IAsyncDisposable
{
    /// <summary>What its requests are counted under, apart from the chat's.</summary>
    private const string Purpose = "warm";

    /// <summary>The longest the chat's end waits for a request still on its way.</summary>
    private static readonly TimeSpan LongestEnd = TimeSpan.FromSeconds(1);

    private readonly CancellationTokenSource _end = new();
    private readonly string _session = $"{Purpose}_{Guid.NewGuid():N}";
    private Task _asking = Task.CompletedTask;
    private bool _hasFailed;

    /// <summary>Starts asking. It never waits for the model.</summary>
    public void Start() => _asking = Task.Run(() => KeepAskingAsync(_end.Token), CancellationToken.None);

    /// <summary>Ends the asking, within a second even where the model hangs.</summary>
    public async ValueTask DisposeAsync()
    {
        await _end.CancelAsync();
        await Task.WhenAny(_asking, Task.Delay(LongestEnd));
        client.Dispose();
    }

    /// <summary>Asks, waits and asks again until the chat ends.</summary>
    private async Task KeepAskingAsync(CancellationToken end)
    {
        try
        {
            while (!end.IsCancellationRequested)
            {
                await AskAsync(end);
                await Task.Delay(every, clock, end);
            }
        }
        catch (OperationCanceledException) when (end.IsCancellationRequested)
        {
            // The chat ended.
        }
    }

    /// <summary>
    /// Asks once. A failure is told in the log as the first of its run, and never on the screen.
    /// </summary>
    private async Task AskAsync(CancellationToken end)
    {
        using var usage = UsageScope.Begin(Purpose, host: Purpose, session: _session);
        try
        {
            await client.GetResponseAsync(request.Messages, request.Options, end);
            _hasFailed = false;
        }
        // Whatever it was, a server that isn't on or one that took too long, the chat goes on without it.
        catch (Exception failure) when (!end.IsCancellationRequested)
        {
            if (_hasFailed) return;

            _hasFailed = true;
            var fault = new WarmingFaultHoles(failure.GetType().Name);
            log.Log(LogLevel.Information, WarmingLogMessage.NotReady, fault);
        }
    }
}
