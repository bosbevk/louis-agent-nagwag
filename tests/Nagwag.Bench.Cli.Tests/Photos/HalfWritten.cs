namespace Nagwag.Bench.Cli.Tests.Photos;

/// <summary>A new file whose disk is full after half of the first write.</summary>
internal sealed class HalfWritten(string path)
    : FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, bufferSize: 0)
{
    /// <summary>Writes half of it, and then fails as a full disk does.</summary>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        base.Write(buffer[..(buffer.Length / 2)]);
        throw new IOException("There is not enough space on the disk.");
    }
}
