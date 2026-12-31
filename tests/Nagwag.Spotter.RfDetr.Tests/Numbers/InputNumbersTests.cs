using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Tests.Numbers;

/// <summary>The pressed pixels become the numbers the model was made to take.</summary>
public sealed class InputNumbersTests
{
    private const int Pixels = LoadedModel.Side * LoadedModel.Side;

    /// <summary>
    /// A white pixel and a black one, worked out by hand from the maker's means 0.485, 0.456, 0.406 and spreads 0.229,
    /// 0.224, 0.225: red stands first for every pixel, then green, then blue.
    /// </summary>
    [Test]
    public void BlackAndWhite_GiveTheMakersNumbers()
    {
        var pixels = new float[Pixels * 3];
        pixels[0] = pixels[1] = pixels[2] = 255;

        var numbers = InputNumbers.From(pixels);

        Assert.That(numbers[0], Is.EqualTo(2.248908).Within(1e-5));
        Assert.That(numbers[Pixels], Is.EqualTo(2.428571).Within(1e-5));
        Assert.That(numbers[2 * Pixels], Is.EqualTo(2.64).Within(1e-5));
        Assert.That(numbers[1], Is.EqualTo(-2.117904).Within(1e-5));
        Assert.That(numbers[Pixels + 1], Is.EqualTo(-2.035714).Within(1e-5));
        Assert.That(numbers[(2 * Pixels) + 1], Is.EqualTo(-1.804444).Within(1e-5));
    }

    /// <summary>Pixels of another square are refused.</summary>
    [Test]
    public void AnotherNumberOfPixels_IsRefused() =>
        Assert.That(() => InputNumbers.From(new float[Pixels]), Throws.ArgumentException);
}
