using System.Text.Json;
using LouisAgent.Choices;
using ModelContextProtocol;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Connection;

namespace Nagwag.Packs.Watch.Noticing.Asking;

/// <summary>
/// Reads the two sensors of the Eye at this address, over a connection of its own that it keeps from one ask to the
/// next. It asks the Eye for nothing else.
/// </summary>
/// <param name="address">Where the Eye answers. With none there is nobody to ask.</param>
/// <param name="patience">How long one reply may take.</param>
internal sealed class EyeSensorReader(Uri? address, TimeSpan patience) : IAsyncDisposable
{
    /// <summary>The most bytes one reply may hold: a true reading takes fewer than five thousand.</summary>
    private const int ReplyBytes = 16 * 1024;

    private EyeConnection? _kept;

    /// <summary>What both sensors say now. Even an unreadable answer shows that the Eye is there.</summary>
    public async Task<PresenceAnswer> ReadAsync(CancellationToken givenUp)
    {
        if (address is null) return PresenceAnswer.Nothing;

        // Taken out while it is used, so an ask that was left behind never shares it with the next one.
        var eye = Interlocked.Exchange(ref _kept, null);
        try
        {
            eye ??= await EyeConnection.OpenAsync(address, ReplyBytes, patience, givenUp);
            var answer = await eye.Client.CallToolAsync(DeviceTool.MotionGetPresence.Wire(),
                cancellationToken: givenUp);
            var read = PresenceAnswer.ReadFrom(answer);
            eye = Interlocked.Exchange(ref _kept, eye);
            return read;
        }
        catch (Exception unread) when (unread is McpProtocolException or JsonException)
        {
            return PresenceAnswer.Unread;
        }
        finally
        {
            // One that failed is never used again, so the next ask opens a new one and can't fail for the same reason.
            if (eye is not null) await eye.DisposeAsync();
        }
    }

    /// <summary>Closes the connection it kept.</summary>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _kept, null) is { } eye) await eye.DisposeAsync();
    }
}
