using System.Buffers.Binary;
using SkiaSharp;

namespace Nagwag.Pictures.Opening;

/// <summary>Checks the JPEG before decoding any pixels, for whoever works on them.</summary>
internal static class OpenedPicture
{
    /// <summary>
    /// The picture without the strip at its bottom. The caller owns the returned bitmap, including when there was no
    /// strip.
    /// </summary>
    public static SKBitmap Open(byte[] jpeg, int stripHeight)
    {
        using var full = OpenWhole(jpeg, stripHeight);
        var picture = new SKBitmap();
        try
        {
            if (!full.ExtractSubset(picture, new SKRectI(0, 0, full.Width, full.Height - stripHeight)))
                throw new PictureRefusedException(PictureFault.Unreadable);
            return picture;
        }
        catch
        {
            picture.Dispose();
            throw;
        }
    }

    /// <summary>
    /// A native library can fail to load when a drawing type is first used. One of another version loads, and then
    /// stops that first use as an operation that isn't valid.
    /// </summary>
    public static bool IsMissingLibrary(Exception fault) => fault.GetBaseException() switch
    {
        DllNotFoundException or EntryPointNotFoundException or BadImageFormatException => true,
        InvalidOperationException => fault is TypeInitializationException,
        _ => false
    };

    /// <summary>
    /// The whole picture, its strip with it, once the picture above the strip is one we take. The caller owns it.
    /// </summary>
    public static SKBitmap OpenWhole(byte[] jpeg, int stripHeight)
    {
        if (jpeg.Length > OpeningLimits.MaxBytes || stripHeight > OpeningLimits.MaxStripHeight)
            throw new PictureRefusedException(PictureFault.TooLarge);
        if (stripHeight < 0) throw new PictureRefusedException(PictureFault.BoxOutside);

        var size = FindSize(jpeg) ?? throw new PictureRefusedException(PictureFault.Unreadable);
        int height = size.Height - stripHeight;
        if (height <= 0) throw new PictureRefusedException(PictureFault.BoxOutside);
        if (size.Width > OpeningLimits.MaxWidth || height > OpeningLimits.MaxHeight)
            throw new PictureRefusedException(PictureFault.TooLarge);

        using var data = SKData.CreateCopy(jpeg);
        using var codec = SKCodec.Create(data);
        if (codec is null || codec.EncodedFormat != SKEncodedImageFormat.Jpeg)
            throw new PictureRefusedException(PictureFault.Unreadable);
        if (codec.EncodedOrigin != SKEncodedOrigin.TopLeft)
            throw new PictureRefusedException(PictureFault.Turned);

        var info = codec.Info;
        if (info.Width != size.Width || info.Height != size.Height)
            throw new PictureRefusedException(PictureFault.Unreadable);
        var full = new SKBitmap(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
        if (codec.GetPixels(full.Info, full.GetPixels()) == SKCodecResult.Success) return full;

        full.Dispose();
        throw new PictureRefusedException(PictureFault.Unreadable);
    }

    /// <summary>
    /// The size in the frame header, even when it is too large for a codec to open; none when it can't be read.
    /// </summary>
    public static PictureSize? FindSize(ReadOnlySpan<byte> jpeg)
    {
        const byte marker = 0xff;
        const byte start = 0xd8;
        const byte scan = 0xda;
        const byte end = 0xd9;
        if (jpeg.Length < 2 || jpeg[0] != marker || jpeg[1] != start) return null;

        jpeg = jpeg[2..];
        while (jpeg.Length >= 4 && jpeg[0] == marker)
        {
            jpeg = jpeg[1..];
            if (jpeg[0] == marker) continue;
            byte kind = jpeg[0];
            if (kind is scan or end) break;
            jpeg = jpeg[1..];
            int length = BinaryPrimitives.ReadUInt16BigEndian(jpeg);
            if (length < 2 || length > jpeg.Length) break;

            // A frame starts with the length, precision, height and width. Skip comments and other headers whole.
            if (kind is 0xc0 or 0xc1 or 0xc2)
            {
                if (length < 7) break;
                return new PictureSize(BinaryPrimitives.ReadUInt16BigEndian(jpeg[5..]),
                    BinaryPrimitives.ReadUInt16BigEndian(jpeg[3..]));
            }

            jpeg = jpeg[length..];
        }

        return null;
    }
}
