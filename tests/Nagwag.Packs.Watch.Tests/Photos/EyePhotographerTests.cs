using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Tests.Photos;

/// <summary>What asking for a photo comes to before anything is sent.</summary>
public sealed class EyePhotographerTests
{
    /// <summary>With no address there is no Eye to ask, and that is said as any lost Eye is.</summary>
    [Test]
    public async Task WithNoAddress_TheEyeIsLost()
    {
        PhotoFailure? why = null;
        try
        {
            await new EyePhotographer(null, PhotoLimits.Default).TakeAsync(CancellationToken.None);
        }
        catch (PhotoFailedException failure)
        {
            why = failure.Why;
        }

        Assert.That(why, Is.EqualTo(PhotoFailure.EyeLost));
    }
}
