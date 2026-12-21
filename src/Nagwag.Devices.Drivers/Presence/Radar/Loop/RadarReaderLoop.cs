using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;

namespace Nagwag.Devices.Drivers.Presence.Radar.Loop;

/// <summary>
/// Reads the radar's serial link until the driver stops it: hands the watch each report and each refusal, closes a
/// link silent past its bound, and after a loss notes it, waits, and opens a fresh link, waiting longer after each
/// loss in a row.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class RadarReaderLoop(
    IRadarSerialPort port,
    RadarWatch watch,
    PresenceLimits limits,
    IPresenceJournal journal,
    TimeProvider time)
{
    // A basic report is 23 bytes, so one read has room for several, however the serial port hands them over.
    private const int BufferLength = 256;

    /// <summary>Reads until the stop token is cancelled, then ends quietly, whatever the link was doing.</summary>
    public async Task RunAsync(CancellationToken stopping)
    {
        var backoff = new ReopenBackoff(limits);
        var buffer = new byte[BufferLength];
        while (!stopping.IsCancellationRequested)
        {
            var failure = await ReadUntilLostAsync(buffer, backoff, stopping);

            // Whatever ends a link once the stop has come, a read failed by its close included, is the stop.
            if (stopping.IsCancellationRequested) return;

            Note(watch.ObserveLinkLost(time.GetTimestamp()), failure);
            await Task.Delay(backoff.TakeDelay(), time, stopping)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>
    /// Opens a fresh link and reads it until it is lost, and gives the failure that lost it, none when the far end
    /// closed it.
    /// </summary>
    private async Task<Exception?> ReadUntilLostAsync(byte[] buffer, ReopenBackoff backoff,
        CancellationToken stopping)
    {
        IRadarConnection connection;
        try
        {
            connection = await port.OpenAsync(stopping);
        }
        catch (Exception failure)
        {
            return failure;
        }

        // The link is closed once, by whoever comes first: the stop, which ends a read that ignores its token, on a
        // thread of its own so a close that hangs never holds up the stop; the link's silence, the same way; or the
        // loop, once the link is lost.
        var closing = new Lazy<Task>(() => CloseAsync(connection));
        using var silence = new CancellationTokenSource(limits.LinkSilenceBound, time);
        await using var closeAtTheStop = stopping.Register(() => Task.Run(() => closing.Value));
        await using var closeAtTheSilence = silence.Token.Register(() => Task.Run(() => closing.Value));
        try
        {
            return await ReadAsync(connection, buffer, backoff, silence, stopping);
        }
        finally
        {
            await closing.Value;
        }
    }

    /// <summary>
    /// Reads the link until a read fails, the far end closes it or it goes silent past its bound, and hands the watch
    /// what came.
    /// </summary>
    private async Task<Exception?> ReadAsync(IRadarConnection connection, byte[] buffer, ReopenBackoff backoff,
        CancellationTokenSource silence, CancellationToken stopping)
    {
        // Each link gets its own reader, so half a frame from a lost link is never joined to the next one's bytes.
        var reader = new RadarFrameReader();
        var refused = 0;
        while (true)
        {
            int count;
            try
            {
                count = await connection.ReadAsync(buffer, stopping);
            }
            catch (Exception failure)
            {
                // A read failed by the silence's close is the silence, a timeout, unless the stop came too.
                var silent = silence.IsCancellationRequested && !stopping.IsCancellationRequested;
                return silent ? new TimeoutException() : failure;
            }

            if (count == 0) return null;

            // Bytes that came start the link's one silence timer again, rather than a timer for every read.
            silence.CancelAfter(limits.LinkSilenceBound);
            refused = Take(reader, buffer.AsSpan(0, count), refused, backoff);
        }
    }

    /// <summary>
    /// Hands the watch each report the bytes completed, then the frames refused since, and gives the reader's count
    /// of refusals now.
    /// </summary>
    private int Take(RadarFrameReader reader, ReadOnlySpan<byte> arrived, int refusedBefore, ReopenBackoff backoff)
    {
        var reports = reader.Read(arrived);
        var at = time.GetTimestamp();
        foreach (var report in reports)
            Note(watch.ObserveFrame(report, at));

        // A frame that passed every check proves the link, so the next loss waits only the first delay again.
        if (reports.Count > 0) backoff.Reset();

        // The refusals go after the frames, so one in the same read breaks the run of good frames a recovery counts.
        Note(watch.ObserveRefused(reader.RefusedCount - refusedBefore, at));
        return reader.RefusedCount;
    }

    /// <summary>Sends the journal each change the watch gave, the failure behind a lost link with its note.</summary>
    private void Note(IReadOnlyList<PresenceCause> changes, Exception? failure = null)
    {
        foreach (var cause in changes)
        {
            var behind = cause == PresenceCause.RadarLinkLost ? failure : null;
            var note = new PresenceNote(DevicePart.Radar, cause, behind);
            try
            {
                journal.Write(note);
            }
            catch (Exception)
            {
                // The journal is the program's; whatever it does wrong, the reader carries on.
            }
        }
    }

    /// <summary>Closes a link, which is thrown away whether or not its close works.</summary>
    private static async Task CloseAsync(IRadarConnection connection)
    {
        try
        {
            await connection.DisposeAsync();
        }
        catch (Exception)
        {
            // A link that fails to close is never used again all the same.
        }
    }
}
