namespace Nagwag.Packs.Watch.Photos.Showing;

/// <summary>
/// Where a person sees a photo: the picture viewer of their own computer, or a web page. Its words go to the AI, so
/// they are fixed ones of ours and never hold a full path, a link or the photo.
/// </summary>
public interface IPhotoScreen
{
    /// <summary>Why no photo can be shown here, or none when one can. It is asked before a picture is taken.</summary>
    string? WhyNot();

    /// <summary>
    /// Hands this photo to the person's screen. When that fails it says why, in words that lead up to the Eye's own
    /// sentence about the photo, which the tool puts after them; it says nothing when it went well.
    /// </summary>
    Task<string?> ShowAsync(EyePhoto photo, CancellationToken cancellationToken);
}
