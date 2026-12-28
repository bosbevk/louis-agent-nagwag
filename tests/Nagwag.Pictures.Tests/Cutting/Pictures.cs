using SkiaSharp;

namespace Nagwag.Pictures.Tests.Cutting;

/// <summary>Draws the photos used by the cutter tests.</summary>
internal static class Pictures
{
    /// <summary>A single tone over the whole picture.</summary>
    public static byte[] Grey(int width, int height, byte value) =>
        Draw(width, height, canvas => canvas.Clear(new SKColor(value, value, value)));

    /// <summary>A patch with straight edges in the drawn photo.</summary>
    public static void Patch(SKCanvas canvas, int x, int y, int width, int height, SKColor colour)
    {
        using var paint = new SKPaint { Color = colour };
        canvas.DrawRect(x, y, width, height, paint);
    }

    /// <summary>Draw a picture and give the test only its JPEG.</summary>
    public static byte[] Draw(int width, int height, Action<SKCanvas> draw)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap)) draw(canvas);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 100);
        return data.ToArray();
    }

    /// <summary>What the cut actually holds once a reader opens it.</summary>
    public static SKBitmap Open(byte[] jpeg) => SKBitmap.Decode(jpeg) ?? throw new InvalidOperationException();
}
