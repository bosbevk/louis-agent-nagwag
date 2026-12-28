using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Pictures;
using Nagwag.Devices.Service.Frames.Strip.Drawing;
using Nagwag.Devices.Service.Frames.Strip.Words;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;

/// <summary>Which test picture a request is said to hold, on pictures with the real strip under them.</summary>
[Category("Integration")]
public class SentPicturesTests
{
    /// <summary>A picture under its strip is found as itself, whatever the strip says, and as no other.</summary>
    [Test]
    public void APictureUnderItsStrip_IsFoundAsItselfAlone(
        [Values] EvalPicture picture, [Values("1 May 2026, 00:00", "28 December 2026, 23:59")] string takenAt)
    {
        var request = RequestWith(JoinStrip(picture, takenAt));

        var found = Enum.GetValues<EvalPicture>().Where(one => SentPictures.HoldsPicture(request, one));

        Assert.That(found, Is.EqualTo(new[] { picture }));
    }

    /// <summary>A picture cut short isn't found, whether the cut is in the photo or only in the strip.</summary>
    [Test]
    public void APictureCutShort_IsNotFound([Values] EvalPicture picture)
    {
        var joined = JoinStrip(picture, "28 December 2026, 14:35");

        Assert.Multiple(() =>
        {
            Assert.That(SentPictures.HoldsPicture(RequestWith(joined[..(joined.Length / 2)]), picture), Is.False);
            Assert.That(SentPictures.HoldsPicture(RequestWith(joined[..^2]), picture), Is.False);
        });
    }

    /// <summary>A picture that lost its strip on the way isn't found either.</summary>
    [Test]
    public void APictureWithNoStrip_IsNotFound([Values] EvalPicture picture) =>
        Assert.That(SentPictures.HoldsPicture(RequestWith(EvalPictures.Read(picture)), picture), Is.False);

    /// <summary>The picture as the pretend Eye hands it over.</summary>
    private static byte[] JoinStrip(EvalPicture picture, string takenAt)
    {
        var words = new StripWords(takenAt, true);
        return new JoinedStripPainter().Paint(EvalPictures.Read(picture), words, CancellationToken.None).Jpeg.ToArray();
    }

    /// <summary>A request with only this picture in it.</summary>
    private static KeptRequest RequestWith(byte[] jpeg)
    {
        var message = new ChatMessage(ChatRole.User, [new DataContent(jpeg, "image/jpeg")]);
        return KeptRequest.Of([message], null);
    }
}
