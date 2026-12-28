using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Cutting;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Photos.Cutting;

/// <summary>A place cut from a photo by itself, with no turn, no looks and no reader.</summary>
public sealed class PlaceCutterTests
{
    /// <summary>A man's place in the night photo of 1280 by 960: from 320, 240 to 640, 720.</summary>
    private static readonly ViewArea Man = new(0.25, 0.25, 0.25, 0.5);

    /// <summary>The place comes out of the photo with half its size round it, as a picture of that size.</summary>
    [Test]
    public async Task APlace_IsCutFromThePhotoAlone()
    {
        var night = await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

        var cut = PlaceCutter.Cut(new EyePhoto(night, ""), Man, Closeness.WithRoom);

        Assert.Multiple(() =>
        {
            Assert.That(cut.Box, Is.EqualTo(new PictureBox(160, 0, 800, 960)));
            Assert.That(PictureSize.TryRead(cut.Jpeg), Is.EqualTo(new PictureSize(640, 960)));
        });
    }

    /// <summary>Bytes that are no picture are refused, and no picture comes out of them.</summary>
    [Test]
    public void APhotoThatCantBeRead_IsRefused() =>
        Assert.That(() => PlaceCutter.Cut(new EyePhoto(new byte[] { 1, 2, 3 }, ""), Man, Closeness.WithRoom),
            Throws.TypeOf<PictureRefusedException>()
                .With.Property(nameof(PictureRefusedException.Fault)).EqualTo(PictureFault.Unreadable));
}
