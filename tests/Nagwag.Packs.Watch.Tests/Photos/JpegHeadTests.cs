using Nagwag.Packs.Watch.Photos;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Photos;

/// <summary>
/// A picture's height is read from its JPEG's head alone, and bytes that don't say it plainly have none: never a
/// guess, an error or a search without an end.
/// </summary>
public sealed class JpegHeadTests
{
    /// <summary>The marker every JPEG starts with.</summary>
    private static readonly byte[] Start = [0xFF, 0xD8];

    /// <summary>The part that opens a picture of 1357 rows and 2304 columns.</summary>
    private static readonly byte[] Frame = [0xFF, 0xC0, 0, 7, 8, 0x05, 0x4D, 0x09, 0x00];

    /// <summary>A header with a preview's own small picture inside, 9 rows high, which isn't the picture.</summary>
    private static readonly byte[] Preview = [0xFF, 0xE1, 0, 13, 0xFF, 0xD8, 0xFF, 0xC0, 0, 7, 8, 0, 9, 0, 9];

    /// <summary>The height is the picture's own, whatever stands before it, and no pixel need be there.</summary>
    [Test]
    public void TheHead_TellsTheHeight() =>
        Assert.Multiple(() =>
        {
            Assert.That(JpegHead.FindHeight([.. Start, .. Frame]), Is.EqualTo(1357));
            Assert.That(JpegHead.FindHeight([.. Start, .. Preview, .. Frame]), Is.EqualTo(1357), "a preview");
            Assert.That(JpegHead.FindHeight([.. Start, 0xFF, 0xFF, .. Frame]), Is.EqualTo(1357), "filling");
        });

    /// <summary>Bytes that end early or lead nowhere have no height.</summary>
    [Test]
    public void ATwistedHead_HasNoHeight()
    {
        byte[] whole = [.. Start, .. Preview, .. Frame];
        var filling = new byte[1024 * 1024];
        filling.AsSpan().Fill(0xFF);
        Assert.Multiple(() =>
        {
            for (var length = 0; length < whole.Length; length++)
                Assert.That(JpegHead.FindHeight(whole.AsSpan(..length)), Is.Null, $"{length} bytes");

            Assert.That(JpegHead.FindHeight([.. Start, .. filling]), Is.Null, "nothing but filling");
            Assert.That(JpegHead.FindHeight([.. Start, 0xFF, 0xE0, 0, 0, .. Frame]), Is.Null, "a length of 0");
            Assert.That(JpegHead.FindHeight([.. Start, 0xFF, 0xC0, 0, 6, 8, 5, 77, 9, 0]), Is.Null, "a short part");
            Assert.That(JpegHead.FindHeight([.. Start, 0xFF, 0xDA, 0, 2, .. Frame]), Is.Null, "past the pixels");
        });
    }

    /// <summary>Whatever one byte of a real picture's head becomes, it is never an error.</summary>
    [Test]
    public void AChangedByte_NeverThrows()
    {
        var picture = RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg");
        var head = File.ReadAllBytes(picture)[..1000];
        Assert.That(JpegHead.FindHeight(head), Is.EqualTo(960));

        for (var place = 0; place < head.Length; place++)
        {
            var was = head[place];
            for (var value = 0; value <= byte.MaxValue; value++)
            {
                head[place] = (byte)value;
                JpegHead.FindHeight(head);
            }

            head[place] = was;
        }
    }
}
