using LouisAgent.Abstractions.Messages;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Service.Messages.Reads;

namespace Nagwag.Devices.Service.FastPhotos.Reading;

/// <summary>
/// Lets one answer with a watch's photos exist at a time, from when it is written out until the last of it is sent, so
/// slow readers never fill the device's memory. Whoever asks meanwhile is told to ask again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class AnswerTurn(TimeProvider clock)
{
    private readonly SemaphoreSlim _turn = new(1, 1);

    // The web call this work belongs to. It follows the work, so the read finds the call it came in with.
    private readonly AsyncLocal<WebCall?> _call = new();

    /// <summary>How long a read waits for the answer before it to be gone.</summary>
    public static TimeSpan LongestWait { get; } = TimeSpan.FromSeconds(2);

    /// <summary>How long one answer may take to be sent. After that its connection is cut.</summary>
    public static TimeSpan LongestSending { get; } = TimeSpan.FromSeconds(30);

    /// <summary>Runs one web call, and frees the turn it took once its answer is sent or its caller is gone.</summary>
    public async Task CarryAsync(HttpContext context, RequestDelegate next)
    {
        using var call = new WebCall(context, _turn, clock);
        _call.Value = call;
        await next(context);
    }

    /// <summary>
    /// Writes an answer out in its turn, or refuses when the one before it isn't gone in time. With no web call around
    /// it, as in memory, the turn ends with the writing.
    /// </summary>
    public async ValueTask<ReadResourceResult> WriteAsync(
        Func<ReadResourceResult> write, CancellationToken cancellationToken)
    {
        if (!await _turn.WaitAsync(LongestWait, cancellationToken))
            throw new McpException(MessageText.Template(ReadToolMessage.WatchPhotosBusy));

        if (_call.Value is { } call)
        {
            call.KeepTurn();
            return write();
        }

        try
        {
            return write();
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>One web call, which gives back the turn it keeps when it ends.</summary>
    private sealed class WebCall(HttpContext context, SemaphoreSlim turn, TimeProvider clock) : IDisposable
    {
        private readonly Lock _gate = new();
        private ITimer? _late;
        private bool _hasEnded;

        /// <summary>
        /// Keeps the turn, already taken, until the call ends. One that has ended gives it straight back, and its work
        /// goes no further.
        /// </summary>
        public void KeepTurn()
        {
            lock (_gate)
            {
                if (!_hasEnded)
                {
                    _late = clock.CreateTimer(_ => Cut(), null, LongestSending, Timeout.InfiniteTimeSpan);
                    return;
                }
            }

            turn.Release();
            throw new OperationCanceledException();
        }

        /// <summary>Ends the call, and frees the turn if it kept one.</summary>
        public void Dispose()
        {
            lock (_gate)
            {
                _hasEnded = true;
                if (_late is null) return;

                _late.Dispose();
            }

            turn.Release();
        }

        /// <summary>
        /// Cuts the connection of a call that still sends. The server uses a call's context again once it has ended, so
        /// it isn't touched after that.
        /// </summary>
        private void Cut()
        {
            lock (_gate)
                if (!_hasEnded)
                    context.Abort();
        }
    }
}
