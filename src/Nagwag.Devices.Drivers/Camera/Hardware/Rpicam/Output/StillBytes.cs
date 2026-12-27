namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

/// <summary>All that the still utility writes on standard output: its picture, and what it says of it after.</summary>
internal static class StillBytes
{
    /// <summary>How much is read at a time.</summary>
    private const int ChunkBytes = 64 * 1024;

    /// <summary>
    /// Reads the output to its end, or as far as it came when called off or when its pipe is torn down, and gives none
    /// as soon as it is longer than this.
    /// </summary>
    public static async Task<byte[]?> ReadAsync(Stream output, int capBytes, CancellationToken cancellationToken)
    {
        // The cap counts everything written, the metadata after the JPEG too.
        using var written = new MemoryStream();
        var chunk = new byte[ChunkBytes];
        try
        {
            int read;
            while ((read = await output.ReadAsync(chunk, cancellationToken)) > 0)
            {
                written.Write(chunk, 0, read);
                if (written.Length > capBytes) return null;
            }
        }
        catch (Exception torn) when (torn is IOException or ObjectDisposedException)
        {
            // The child's end of the pipe went away mid-read; what came is judged as it is.
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // A utility that wrote its picture and then hung had said how warm the camera is, and that still counts.
        }

        return written.ToArray();
    }
}
