using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Tests.Photos;

/// <summary>What a photo writes of itself, on a log say.</summary>
public sealed class EyePhotoTests
{
    /// <summary>It tells its size and none of the Eye's words, which are text from outside.</summary>
    [Test]
    public void ItsOwnText_HasNoneOfTheEyesWords()
    {
        var photo = new EyePhoto(new byte[1234], "Taken at noon.");

        Assert.That(photo.ToString(), Is.EqualTo("EyePhoto, 1234 bytes"));
    }
}
