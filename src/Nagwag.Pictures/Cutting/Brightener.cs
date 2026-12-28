using SkiaSharp;

namespace Nagwag.Pictures.Cutting;

/// <summary>Measures the place itself and applies the same curve to every colour in the cut.</summary>
internal static class Brightener
{
    private const double Target = 0.35;
    private const double Strongest = 2.5;

    /// <summary>Lift the cut in the private decoded bitmap. A curve that changes no channel gives no label.</summary>
    public static bool Lift(SKBitmap picture, PictureBox box, PictureBox light)
    {
        using var map = picture.PeekPixels();
        var pixels = map.GetPixelSpan();
        double quarter = Quarter(pixels, map.RowBytes, light);
        if (quarter >= Target) return false;
        double strength = quarter == 0 ? Strongest : Math.Clamp(Math.Log(quarter) / Math.Log(Target), 1, Strongest);
        Span<byte> curve = stackalloc byte[256];
        for (int i = 0; i < curve.Length; i++)
            curve[i] = (byte)Math.Round(255 * Math.Pow(i / 255.0, 1 / strength));

        bool changed = false;
        for (int y = box.Top; y < box.Bottom; y++)
        {
            int start = y * map.RowBytes + box.Left * 4;
            int end = start + (box.Right - box.Left) * 4;
            for (int p = start; p < end; p += 4)
            {
                for (int channel = p; channel < p + 3; channel++)
                {
                    byte lifted = curve[pixels[channel]];
                    changed |= lifted != pixels[channel];
                    pixels[channel] = lifted;
                }
            }
        }
        return changed;
    }

    /// <summary>Find the first level covering a quarter of the pixels by Rec. 709 luma in RGBA order.</summary>
    private static double Quarter(ReadOnlySpan<byte> pixels, int stride, PictureBox light)
    {
        Span<int> counts = stackalloc int[256];
        counts.Clear();
        for (int y = light.Top; y < light.Bottom; y++)
        {
            int start = y * stride + light.Left * 4;
            int end = y * stride + light.Right * 4;
            for (int p = start; p < end; p += 4)
            {
                int luma = (2126 * pixels[p] + 7152 * pixels[p + 1] + 722 * pixels[p + 2] + 5000) / 10000;
                counts[luma]++;
            }
        }
        int dots = (light.Right - light.Left) * (light.Bottom - light.Top);
        int rank = (dots + 3) / 4;
        int level = 0;
        while (rank > counts[level]) rank -= counts[level++];
        return level / 255.0;
    }
}
