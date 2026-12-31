using System.Globalization;
using Nagwag.Bench.Cli.Photos;

namespace Nagwag.Bench.Cli.Tests.Photos;

/// <summary>A kept photo's name is ours alone, and only a name of ours is ever cleaned up.</summary>
public sealed class PhotoNameTests
{
    /// <summary>A quarter past ten at night in South Africa.</summary>
    private static readonly DateTimeOffset Kept = new(2026, 12, 24, 22, 15, 0, TimeSpan.FromHours(2));

    /// <summary>
    /// The name has the time in UTC and sixteen letters of chance, whatever calendar the computer is set to.
    /// </summary>
    [TestCase("en-ZA")]
    [TestCase("th-TH")]
    [TestCase("ar-SA")]
    public void AName_HasTheTimeInUtc_AndChance(string culture)
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            Assert.That(PhotoName.Of(Kept), Does.Match(@"\Aphoto-20261224T201500Z-[0-9a-f]{16}\.jpg\z"));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    /// <summary>Two photos of the same moment have two names.</summary>
    [Test]
    public void TwoOfOneMoment_HaveTwoNames()
    {
        var first = PhotoName.Of(Kept);

        Assert.That(PhotoName.Of(Kept), Is.Not.EqualTo(first));
    }

    /// <summary>The names it gives are the ones it knows again.</summary>
    [Test]
    public void ANameItGives_IsOurs() => Assert.That(PhotoName.IsOurs(PhotoName.Of(Kept)), Is.True);

    /// <summary>A copy with marks has its photo's name and a word more, so the two stand together in a list.</summary>
    [Test]
    public void ACopyWithMarks_IsNamedAfterItsPhoto()
    {
        const string photo = "photo-20261224T201500Z-0123456789abcdef.jpg";

        Assert.That(PhotoName.OfMarked(photo), Is.EqualTo("photo-20261224T201500Z-0123456789abcdef-marked.jpg"));
    }

    /// <summary>A name that differs from ours in one place is somebody else's file.</summary>
    [TestCase("photo-20261224T201500Z-0123456789abcdef.jpg", true)]
    [TestCase("", false)]
    [TestCase("holiday.jpg", false)]
    [TestCase("photo.jpg", false)]
    [TestCase("Photo-20261224T201500Z-0123456789abcdef.jpg", false)]
    [TestCase("my-photo-20261224T201500Z-0123456789abcdef.jpg", false)]
    [TestCase("photo-20261324T201500Z-0123456789abcdef.jpg", false)]
    [TestCase("photo-20261224-0123456789abcdef.jpg", false)]
    [TestCase("photo-20261224T201500Z-0123456789abcde.jpg", false)]
    [TestCase("photo-20261224T201500Z-0123456789abcdeg.jpg", false)]
    [TestCase("photo-20261224T201500Z-0123456789abcdef.png", false)]
    [TestCase("photo-20261224T201500Z-0123456789abcdef.jpg.bak", false)]
    [TestCase("photo-20261224T201500Z-0123456789abcdef-copy.jpg", false)]
    [TestCase("photo-20261224T201500Z-0123456789abcdef-marked.jpg", true)]
    [TestCase("photo-20261224T201500Z-0123456789abcdef-marked-marked.jpg", false)]
    [TestCase("photo-20261224T201500Z-marked.jpg", false)]
    [TestCase("photos-20261224T201500Z-0123456789abcdef.html", true)]
    [TestCase("photos-20261224T201500Z-0123456789abcdef.jpg", false)]
    [TestCase("photo-20261224T201500Z-0123456789abcdef.html", false)]
    public void AName_IsOursOnlyWhole(string name, bool ours) => Assert.That(PhotoName.IsOurs(name), Is.EqualTo(ours));
}
