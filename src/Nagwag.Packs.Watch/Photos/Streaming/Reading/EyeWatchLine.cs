using System.Text.Json;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Kept.Reading;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Connection;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Photos.Streaming.Reading;

/// <summary>The real connection to an Eye, over which it is asked for a watch and its queue is read.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class EyeWatchLine : IWatchLine
{
    /// <summary>What the queue's address holds before the device's own name.</summary>
    private const string BeforeTheName = "nagwag://camera/";

    private readonly EyeConnection _eye;

    /// <summary>Where the queue is read; none when the Eye offers none.</summary>
    private readonly KeptAddress? _queue;

    private readonly WatchLog _log;

    /// <summary>Over a connection that is open, which it closes when it is let go.</summary>
    private EyeWatchLine(EyeConnection eye, KeptAddress? queue, WatchLog log) =>
        (_eye, _queue, _log) = (eye, queue, log);

    /// <summary>Reaches the Eye at this address, and looks whether it offers a queue.</summary>
    public static async Task<IWatchLine> OpenAsync(Uri? address, PhotoLimits limits, WatchLog log,
        CancellationToken ending)
    {
        if (address is null) throw new PhotoFailedException(PhotoFailure.EyeLost);

        var eye = await EyeConnection.OpenAsync(address, limits.ReplyBytes, limits.Time, ending);
        try
        {
            var hasResources = eye.Client.ServerCapabilities.Resources is not null;
            var offered = hasResources ? await eye.Client.ListResourceTemplatesAsync(cancellationToken: ending) : [];
            var queues = offered.Select(one => FindQueue(one.ProtocolResourceTemplate)).OfType<KeptAddress>();
            return new EyeWatchLine(eye, queues.FirstOrDefault(), log);
        }
        catch
        {
            await eye.DisposeAsync();
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<StreamTrouble?> AskAsync(CancellationToken ending)
    {
        if (_queue is null) return StreamTrouble.NotOffered;

        var answer = await _eye.Client.CallToolAsync(DeviceTool.CameraWatch.Wire(), cancellationToken: ending);
        return TroubleIn(answer, _log);
    }

    /// <inheritdoc />
    public async Task<KeptGroup> ReadAsync(KeptNumber? after, CancellationToken ending)
    {
        if (_queue is not { } queue) throw new PhotoFailedException(PhotoFailure.EyeLost);

        var answer = await _eye.Client.ReadResourceAsync(queue.WriteAfter(after), cancellationToken: ending);
        return KeptGroup.Of(answer, queue, after);
    }

    /// <inheritdoc />
    public async Task<KeptGroup> FindEndAsync(StartName start, CancellationToken ending)
    {
        if (_queue is not { } queue) throw new PhotoFailedException(PhotoFailure.EyeLost);

        // Nothing comes after a number this far on, so the Eye only says which one it gave last.
        var farPastTheEnd = new KeptNumber(start, long.MaxValue);
        var answer = await _eye.Client.ReadResourceAsync(queue.WriteAfter(farPastTheEnd), cancellationToken: ending);
        return KeptGroup.EndOf(answer, queue, start);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _eye.DisposeAsync();

    /// <summary>Why this answer isn't an open camera, which is written down; none when it is one.</summary>
    internal static StreamTrouble? TroubleIn(CallToolResult answer, WatchLog log)
    {
        if (answer.IsError is true)
        {
            // Whatever the Eye's gate says no for, it is the device's no.
            log.WriteKeptOut(RefusalNote.FindIn(answer.Meta));
            return StreamTrouble.NotAllowed;
        }

        var reply = answer.StructuredContent?.Deserialize<WatchReply>(WatchWire.Options) ??
                    throw new PhotoFailedException(PhotoFailure.EyeLost);
        var trouble = TroubleIn(reply);
        if (trouble is not null) log.WriteClosed(reply);
        return trouble;
    }

    /// <summary>Why this answer isn't an open camera; none when it is one.</summary>
    internal static StreamTrouble? TroubleIn(WatchReply reply) => (reply.State, reply.Reason) switch
    {
        (WatchState.Open, _) => null,
        (_, WatchReason.Heat) => StreamTrouble.TooWarm,
        (_, WatchReason.HeatUnread) => StreamTrouble.WarmthUnread,
        (_, WatchReason.OneSensorUsedUp) => StreamTrouble.OneSensorUsedUp,
        _ => StreamTrouble.NotAllowed
    };

    /// <summary>The queue this template is the address of; none when it is another's, or not written as ours.</summary>
    internal static KeptAddress? FindQueue(ResourceTemplate offered)
    {
        if (offered.Name != DeviceResource.CameraWatchPhotos.Wire()) return null;

        var written = offered.UriTemplate;
        if (!written.StartsWith(BeforeTheName, StringComparison.Ordinal)) return null;

        // Whatever follows the device's name is checked by writing the whole address again.
        var queue = new KeptAddress(written[BeforeTheName.Length..].Split('/')[0]);
        return queue.DeviceId.Length > 0 && queue.Template == written ? queue : null;
    }
}
