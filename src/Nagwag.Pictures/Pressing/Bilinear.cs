using Nagwag.Pictures.Cutting;

namespace Nagwag.Pictures.Pressing;

/// <summary>
/// Presses a box of pixels into a square, reading two pixels each way at the middle of each new one. It never smooths
/// the pixels it passes over, and reads none outside the box.
/// </summary>
internal static class Bilinear
{
    /// <summary>Red, green and blue: how many numbers each pixel of the square has.</summary>
    private const int Colours = 3;

    /// <summary>How many bytes a pixel takes in the picture, its three colours and one unused.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>
    /// The square's numbers from 0 to 255, not rounded, red, green and blue of each pixel, row by row.
    /// </summary>
    /// <param name="pixels">The picture's raw pixels.</param>
    /// <param name="stride">How many bytes one row of the picture takes.</param>
    /// <param name="box">The box of pixels to press, which lies inside the picture.</param>
    /// <param name="side">How many pixels the square has each way.</param>
    public static float[] Press(ReadOnlySpan<byte> pixels, int stride, PictureBox box, int side)
    {
        var across = Reads(box.Right - box.Left, side);
        var down = Reads(box.Bottom - box.Top, side);
        var numbers = new float[side * side * Colours];
        var at = 0;
        foreach (var row in down)
        {
            var upper = pixels[((box.Top + row.Low) * stride)..];
            var lower = pixels[((box.Top + row.High) * stride)..];
            foreach (var column in across)
            {
                var left = (box.Left + column.Low) * BytesPerPixel;
                var right = (box.Left + column.High) * BytesPerPixel;
                for (var colour = 0; colour < Colours; colour++)
                {
                    var top = Between(upper[left + colour], upper[right + colour], column.Part);
                    var bottom = Between(lower[left + colour], lower[right + colour], column.Part);
                    numbers[at++] = Between(top, bottom, row.Part);
                }
            }
        }

        return numbers;
    }

    /// <summary>Which two pixels each new pixel reads along one side of the box.</summary>
    private static Read[] Reads(int length, int side)
    {
        var reads = new Read[side];
        for (var target = 0; target < side; target++)
        {
            // The middle of the new pixel, told in the old ones, and never past the box's own edge.
            var at = Math.Clamp(((target + 0.5) * length / side) - 0.5, 0, length - 1);
            var low = (int)Math.Floor(at);
            reads[target] = new Read(low, Math.Min(low + 1, length - 1), (float)(at - low));
        }

        return reads;
    }

    /// <summary>The value this part of the way from the one to the other.</summary>
    private static float Between(float from, float to, float part) => from + ((to - from) * part);

    /// <summary>The two pixels one new pixel reads, and how far it lies from the first toward the second.</summary>
    private readonly record struct Read(int Low, int High, float Part);
}
