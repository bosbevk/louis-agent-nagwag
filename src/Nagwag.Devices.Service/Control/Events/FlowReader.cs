using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Events.Failures;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes;
using Nagwag.Devices.Service.Settings.Retries;

namespace Nagwag.Devices.Service.Control.Events;

/// <summary>
/// Reads the event flow onto the controller's queue for as long as the camera runs, and opens it again whenever its
/// connection to the board is lost, waiting twice as long each time, up to the longest wait its settings give.
/// </summary>
/// <remarks>
/// Retry with a capped exponential backoff, for the transient fault alone: the contract's FlowLostException is the one
/// failure that passes, so only it is tried again, while any other, or a flow that ends, stops the controller rather
/// than loop over a fault in the code. The waits start again from the first once the flow opens.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0009-an-event-is-written-down-before-it-is-answered.md">decision record 0009: an event is written down before it is answered</seealso>
/// <seealso href="https://learn.microsoft.com/azure/architecture/patterns/retry">Microsoft: the Retry pattern</seealso>
internal sealed class FlowReader(
    IEventFlow flow,
    ControlQueue queue,
    TimeProvider clock,
    IOptions<RetriesOptions> retries,
    ILogger<FlowReader> logger)
{
    /// <summary>How long the next loss waits, or none when it is the first wait's turn.</summary>
    private TimeSpan? _nextWait;

    /// <summary>Says the flow is down, so its outage is logged once and its return once.</summary>
    private bool _isDown;

    /// <summary>Opens and reads the flow until the service stops, through every loss of its connection.</summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            try
            {
                await OpenAndReadAsync(cancellationToken);
            }
            catch (FlowLostException lost)
            {
                await WaitAfterAsync(lost, cancellationToken);
            }
            // A cancellation that isn't the service's stop is the flow stopping on its own, never the reader's to end.
            catch (OperationCanceledException stopped) when (!cancellationToken.IsCancellationRequested)
            {
                throw Ended(stopped);
            }
        }
    }

    /// <summary>Opens the flow, then puts each input on the queue as it comes; a flow that ends has failed.</summary>
    private async Task OpenAndReadAsync(CancellationToken cancellationToken)
    {
        await flow.OpenAsync(cancellationToken);
        Opened();

        await foreach (var input in flow.ReadAllAsync(cancellationToken))
            queue.Write(new ControlInput.FromFlow(input));

        throw Ended(null);
    }

    /// <summary>The flow is open: the waits start again, and the end of an outage is logged.</summary>
    private void Opened()
    {
        _nextWait = null;
        if (!_isDown)
            return;

        _isDown = false;
        logger.LogInformation("{Recovered}", MessageText.Template(ControllerMessage.EventFlowRecovered));
    }

    /// <summary>
    /// Logs the outage as it starts, then waits before the next try, unless the service is stopping, when nothing more
    /// is tried.
    /// </summary>
    private Task WaitAfterAsync(FlowLostException lost, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var first = retries.Value.BoardFirstWait;
        var longest = retries.Value.BoardLongestWait;
        if (!_isDown)
        {
            _isDown = true;
            var why = new EventFlowLostHoles(DiagnosticText.From(lost.InnerException ?? lost), first, longest);
            logger.LogWarning("{Lost}", MessageText.Format(ControllerMessage.EventFlowLost, why));
        }

        // Each wait is twice the one before, up to the longest.
        var wait = _nextWait ?? first;
        _nextWait = wait * 2 < longest ? wait * 2 : longest;
        return Task.Delay(wait, clock, cancellationToken);
    }

    /// <summary>The fault of a flow that stopped while the camera still read it.</summary>
    private static InvalidOperationException Ended(Exception? cause) =>
        new(MessageText.Template(ControllerMessage.EventFlowEnded), cause);
}
