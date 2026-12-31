using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Numbers;

/// <summary>Turns the pressed pixels of a place into the numbers the model takes, as its maker prepares them.</summary>
internal static class InputNumbers
{
    /// <summary>The maker's mean of red, green and blue, as shares of white.</summary>
    private static readonly float[] Mean = [0.485f, 0.456f, 0.406f];

    /// <summary>The maker's spread of the three, likewise.</summary>
    private static readonly float[] Spread = [0.229f, 0.224f, 0.225f];

    /// <summary>
    /// The numbers of one square: every pixel's red, then every green, then every blue, from pixels that hold the three
    /// side by side, each from 0 to 255.
    /// </summary>
    /// <exception cref="ArgumentException">There are more or fewer pixels than the square has.</exception>
    public static float[] From(float[] pixels)
    {
        const int Count = LoadedModel.Side * LoadedModel.Side;
        if (pixels.Length != Mean.Length * Count)
            throw new ArgumentException(null, nameof(pixels));

        var numbers = new float[pixels.Length];
        for (var colour = 0; colour < Mean.Length; colour++)
        {
            for (var pixel = 0; pixel < Count; pixel++)
            {
                var share = pixels[(pixel * Mean.Length) + colour] / 255f;
                numbers[(colour * Count) + pixel] = (share - Mean[colour]) / Spread[colour];
            }
        }

        return numbers;
    }
}
