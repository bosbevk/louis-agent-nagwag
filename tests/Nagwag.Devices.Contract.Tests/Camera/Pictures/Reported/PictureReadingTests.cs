using Nagwag.Devices.Contract.Camera.Pictures.Reported;

namespace Nagwag.Devices.Contract.Tests.Camera.Pictures.Reported;

/// <summary>
/// What a camera says of its lens is kept as it said it, or none. A number no lens or score can have is refused, so a
/// reading can always be written down.
/// </summary>
public sealed class PictureReadingTests
{
    /// <summary>
    /// A lens far away, or nearer than a caller may ask for, is kept, and so is a score of 0 or more, or none of
    /// either.
    /// </summary>
    [TestCase(0d, 0)]
    [TestCase(12d, 9672)]
    [TestCase(null, null)]
    public void AReadingTheCameraCanGive_IsKept(double? lensDioptres, int? score)
    {
        var reading = new PictureReading(lensDioptres, FocusResult.Found, score);

        Assert.That((reading.LensDioptres, reading.Focus, reading.FocusScore),
            Is.EqualTo((lensDioptres, FocusResult.Found, score)));
    }

    /// <summary>A lens distance that is negative or isn't a finite number is refused, naming it.</summary>
    [TestCase(-0.1)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    public void ALensNowhere_IsRefused(double lensDioptres) =>
        AssertRefused(lensDioptres, null, nameof(PictureReading.LensDioptres));

    /// <summary>A negative score is refused, naming it.</summary>
    [Test]
    public void ANegativeScore_IsRefused() => AssertRefused(null, -1, nameof(PictureReading.FocusScore));

    /// <summary>
    /// A negative exposure time, or a gain that is negative or isn't a finite number, is refused, naming it.
    /// </summary>
    [TestCase(-1, 1d, nameof(LightReading.ExposureTime))]
    [TestCase(1, -0.1, nameof(LightReading.Gain))]
    [TestCase(1, double.NaN, nameof(LightReading.Gain))]
    [TestCase(1, double.PositiveInfinity, nameof(LightReading.Gain))]
    public void ALightNoPictureCanHave_IsRefused(int milliseconds, double gain, string wrong) =>
        Assert.That(() => new LightReading(TimeSpan.FromMilliseconds(milliseconds), gain),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo(wrong));

    /// <summary>The reading can't be made, and the refusal names this number.</summary>
    private static void AssertRefused(double? lensDioptres, int? score, string wrong) =>
        Assert.That(() => new PictureReading(lensDioptres, FocusResult.Found, score),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo(wrong));
}
