using System.Text;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

/// <summary>
/// What the still utility said on its errors: the end of it, where its failure is named, and how much it said in all.
/// Every byte is read, so the utility never stalls on a full pipe.
/// </summary>
internal sealed record StderrTail(string Text, long Count)
{
    /// <summary>How much is read at a time.</summary>
    private const int ChunkBytes = 4096;

    /// <summary>
    /// Reads the errors to their end, or as far as they came when called off, keeping the last bytes up to this many
    /// and counting the rest.
    /// </summary>
    public static async Task<StderrTail> DrainAsync(Stream errors, int keptBytes, CancellationToken cancellationToken)
    {
        var kept = new byte[keptBytes];
        var chunk = new byte[ChunkBytes];
        int filled = 0;
        long count = 0;
        try
        {
            int read;
            while ((read = await errors.ReadAsync(chunk, cancellationToken)) > 0)
            {
                count += read;
                filled = Slide(kept, filled, chunk.AsSpan(0, read));
            }
        }
        catch (Exception torn) when (torn is IOException or ObjectDisposedException)
        {
            // A pipe torn down under the read ends the errors where they stand.
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // A utility that explained itself and then hung is still heard: what it said so far is kept.
        }

        return new StderrTail(Encoding.UTF8.GetString(kept, 0, filled), count);
    }

    /// <summary>Adds the new bytes to those kept, keeps the last that fit, and gives how many it kept.</summary>
    private static int Slide(byte[] kept, int filled, ReadOnlySpan<byte> added)
    {
        byte[] joined = [.. kept.AsSpan(0, filled), .. added];
        int from = Math.Max(0, joined.Length - kept.Length);
        joined.AsSpan(from).CopyTo(kept);
        return joined.Length - from;
    }
}
