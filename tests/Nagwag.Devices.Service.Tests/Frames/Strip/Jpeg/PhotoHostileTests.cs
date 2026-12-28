using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Devices.Service.Frames.Strip.Joining;
using Nagwag.Devices.Service.Tests.Frames.Strip.Joining;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Jpeg;

/// <summary>A damaged picture is joined or refused as unknown, never anything else, and never for long.</summary>
public sealed class PhotoHostileTests
{
    private const int Seed = 20261228;

    /// <summary>A photo cut short anywhere gives no half picture and no other failure.</summary>
    [Test, CancelAfter(120_000)]
    public void APhotoCutOff_IsJoinedOrRefused(CancellationToken token)
    {
        var file = ReadSign();
        var head = PhotoHeadReader.Read(file).DataAt;
        var strip = Strips.Plain(1280, 32);

        for (var length = 0; length < file.Length; length += length <= head ? 1 : 97)
            Assert.DoesNotThrow(() => JoinOrRefuse(file[..length], strip, token), "cut to {0} bytes", length);
    }

    /// <summary>A photo with bits flipped is refused, or joined into one that reads whole.</summary>
    [Test, CancelAfter(120_000)]
    public void APhotoWithBitsFlipped_IsJoinedOrRefused(CancellationToken token)
    {
        var file = ReadSign();
        var head = PhotoHeadReader.Read(file).DataAt;
        var strip = Strips.Plain(1280, 32);
        var random = new Random(Seed);

        for (var copy = 0; copy < 2000; copy++)
        {
            // Every other copy is damaged in its head, which is too small a part to be hit by chance.
            var reach = copy % 2 == 0 ? head : file.Length;
            var damaged = (byte[])file.Clone();
            for (var flips = random.Next(1, 9); flips > 0; flips--)
                damaged[random.Next(reach)] ^= (byte)(1 << random.Next(8));

            Assert.DoesNotThrow(() => JoinOrRefuse(damaged, strip, token), "copy {0}", copy);
        }
    }

    /// <summary>The sign, a whole picture of the right kind.</summary>
    private static byte[] ReadSign() =>
        File.ReadAllBytes(RepositoryFolder.PathOf("tests/Nagwag.Bench.Testing/Pictures/sign.jpg"));

    /// <summary>Joins the strip and walks the result whole, taking the one refusal for an answer.</summary>
    private static void JoinOrRefuse(byte[] file, StripBlocks strip, CancellationToken token)
    {
        byte[] joined;
        try
        {
            joined = StripJoiner.Join(file, strip, token);
        }
        catch (UnknownPhotoException)
        {
            // Refused: the one failure a damaged picture may give.
            return;
        }

        PhotoWalk.WalkToTheEnd(joined, PhotoHeadReader.Read(joined), token);
    }
}
