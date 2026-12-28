using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Reading.Fakes;

/// <summary>What one try at reading pictures came to: the reading, or the failure.</summary>
internal sealed record ReadingTry(PictureReading? Reading, ReadingFailedException? Failure)
{
    /// <summary>Far longer than a read on pretend parts takes, so one that hangs fails its own test.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>The smallest thing that starts and ends as a JPEG does, with this byte in between.</summary>
    public static ReadOnlyMemory<byte> Jpeg(byte inside) =>
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, inside, 0xFF, 0xD9 };

    /// <summary>One that says it has this size, and holds no pixels.</summary>
    public static ReadOnlyMemory<byte> Sized(int width, int height) => new byte[]
    {
        0xFF, 0xD8, 0xFF, 0xC0, 0, 7, 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 0xFF, 0xD9
    };

    /// <summary>Reads this many small pictures with that model, within a program's own limits.</summary>
    public static Task<ReadingTry> ReadPicturesAsync(PretendModel model, int pictures = 1)
    {
        var reader = new PictureReader(model, ReadingLimits.Default, TimeProvider.System);
        return CatchFailureAsync(reader.ReadAsync(Jpegs(pictures), CancellationToken.None));
    }

    /// <summary>This many small pictures, each with its own number inside.</summary>
    public static IReadOnlyList<PictureToRead> Jpegs(int count) =>
        [.. Enumerable.Range(1, count).Select(number => new PictureToRead(Jpeg((byte)number), null))];

    /// <summary>Waits for this read to end, and gives its reading, or the failure it threw.</summary>
    public static async Task<ReadingTry> CatchFailureAsync(Task<PictureReading> read)
    {
        try
        {
            return new ReadingTry(await read.WaitAsync(Patience).ConfigureAwait(false), null);
        }
        catch (ReadingFailedException failure)
        {
            return new ReadingTry(null, failure);
        }
    }
}
