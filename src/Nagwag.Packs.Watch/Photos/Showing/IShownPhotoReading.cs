namespace Nagwag.Packs.Watch.Photos.Showing;

/// <summary>What says to the AI what is on a photo the person was just shown.</summary>
public interface IShownPhotoReading
{
    /// <summary>What is in this photo, or why it wasn't read.</summary>
    /// <param name="photo">The photo that was taken.</param>
    /// <param name="whyNotShown">Why the person wasn't given it; none when they were.</param>
    /// <param name="cancellationToken">A person's stop.</param>
    Task<string> TellAsync(EyePhoto photo, string? whyNotShown, CancellationToken cancellationToken);
}
