using System.Runtime.ExceptionServices;
using Nagwag.Pictures.Opening;
using SkiaSharp;
using Opened = (Nagwag.Pictures.Collages.CollagePhoto Photo, SkiaSharp.SKBitmap Picture);

namespace Nagwag.Pictures.Collages.Drawing;

/// <summary>The photos of one visit opened together, the oldest first, and let go together.</summary>
internal sealed class OpenedPhotos : IDisposable
{
    private readonly CollagePhoto[] _photos;

    /// <summary>The picture of each photo; none where it can't be read.</summary>
    private readonly SKBitmap?[] _pictures;

    private OpenedPhotos(IEnumerable<CollagePhoto> photos)
    {
        _photos = [.. photos.OrderBy(photo => photo.Number)];
        _pictures = new SKBitmap?[_photos.Length];
    }

    /// <summary>Each photo that can be read, without its strip.</summary>
    public IReadOnlyList<Opened> Photos =>
        [.. _photos.Zip(_pictures).Where(one => one.Second is not null).Select(one => (one.First, one.Second!))];

    /// <summary>The numbers of those that can't be.</summary>
    public IReadOnlyList<long> LeftOut =>
        [.. _photos.Zip(_pictures).Where(one => one.Second is null).Select(one => one.First.Number)];

    /// <summary>Opens these photos and has one picture drawn of them.</summary>
    /// <param name="photos">Six photos at most, in any order.</param>
    /// <param name="fewest">How many of them have to be readable.</param>
    /// <param name="draw">Draws the picture.</param>
    public static Collage Draw(IReadOnlyList<CollagePhoto> photos, int fewest, Func<OpenedPhotos, Collage> draw)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(photos.Count, CollageSizes.MostPhotos, nameof(photos));
        try
        {
            using var opened = new OpenedPhotos(photos);
            opened.Open();
            return opened.Photos.Count >= fewest
                ? draw(opened)
                : throw new PictureRefusedException(PictureFault.TooFewPhotos);
        }
        catch (Exception fault) when (OpenedPicture.IsMissingLibrary(fault))
        {
            throw new PictureRefusedException(PictureFault.DrawingLibraryMissing);
        }
    }

    /// <summary>Lets every picture go again.</summary>
    public void Dispose()
    {
        foreach (var picture in _pictures)
            picture?.Dispose();
    }

    /// <summary>Opens them side by side, since opening a photo is most of the time a picture of them takes.</summary>
    private void Open()
    {
        try
        {
            Parallel.For(0, _photos.Length, index => _pictures[index] = OpenOrNone(_photos[index]));
        }
        catch (AggregateException faults)
        {
            // Whoever reads the fault gets it as it was thrown, not the bundle it came in.
            ExceptionDispatchInfo.Throw(faults.InnerExceptions[0]);
        }
    }

    /// <summary>A photo without its strip; none when it can't be read.</summary>
    private static SKBitmap? OpenOrNone(CollagePhoto photo)
    {
        try
        {
            return OpenedPicture.Open(photo.Jpeg, photo.StripHeight);
        }
        catch (PictureRefusedException)
        {
            return null;
        }
    }
}
