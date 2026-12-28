using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Jpeg;

/// <summary>A damaged picture is walked or refused as unknown, never anything else, and never for long.</summary>
public sealed class PhotoHostileTests
{
    private const int Seed = 20261228;

    [Test, CancelAfter(120_000)]
    public void APhotoCutOff_IsWalkedOrRefused(CancellationToken token)
    {
        var file = ReadSign();
        var head = PhotoHeadReader.Read(file).DataAt;

        for (var length = 0; length < file.Length; length += length <= head ? 1 : 97)
            Assert.DoesNotThrow(() => WalkOrRefuse(file[..length], token), "cut to {0} bytes", length);
    }

    [Test, CancelAfter(120_000)]
    public void APhotoWithBitsFlipped_IsWalkedOrRefused(CancellationToken token)
    {
        var file = ReadSign();
        var head = PhotoHeadReader.Read(file).DataAt;
        var random = new Random(Seed);

        for (var copy = 0; copy < 2000; copy++)
        {
            // Every other copy is damaged in its head, which is too small a part to be hit by chance.
            var reach = copy % 2 == 0 ? head : file.Length;
            var damaged = (byte[])file.Clone();
            for (var flips = random.Next(1, 9); flips > 0; flips--)
                damaged[random.Next(reach)] ^= (byte)(1 << random.Next(8));

            Assert.DoesNotThrow(() => WalkOrRefuse(damaged, token), "copy {0}", copy);
        }
    }

    /// <summary>The sign, a whole picture of the right kind.</summary>
    private static byte[] ReadSign() =>
        File.ReadAllBytes(RepositoryFolder.PathOf("tests/Nagwag.Bench.Testing/Pictures/sign.jpg"));

    /// <summary>Walks the picture, taking the one refusal for an answer.</summary>
    private static void WalkOrRefuse(byte[] file, CancellationToken token)
    {
        try
        {
            PhotoWalk.WalkToTheEnd(file, PhotoHeadReader.Read(file), token);
        }
        catch (UnknownPhotoException)
        {
            // Refused: the one failure a damaged picture may give.
        }
    }
}
