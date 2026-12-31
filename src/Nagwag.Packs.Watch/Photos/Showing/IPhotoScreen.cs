using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Photos.Showing.Pages;

namespace Nagwag.Packs.Watch.Photos.Showing;

/// <summary>
/// Where a person sees a photo: the picture viewer of their own computer, or a web page. The words it gives back go to
/// the AI, so they are fixed ones of ours and never hold a full path, a link or the photo.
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

    /// <summary>
    /// Hands the person's screen a copy of this photo with marks on it, in the photo's place, and keeps the photo
    /// beside it. It says no when that can't be done, and the caller then shows the photo itself. A screen that knows
    /// no marks always says no.
    /// </summary>
    Task<bool> TryShowMarkedAsync(EyePhoto photo, ReadOnlyMemory<byte> marked, CancellationToken cancellationToken) =>
        Task.FromResult(false);

    /// <summary>
    /// Shows the person these photos together, in this order, each under its own title. It says no when that can't be
    /// done, as a screen that shows one photo at a time always does.
    /// </summary>
    Task<bool> TryShowSeveralAsync(IReadOnlyList<PagePhoto> several, CancellationToken cancellationToken) =>
        Task.FromResult(false);

    /// <summary>
    /// Tells the person, in the program's own words, that whoever read the photo couldn't tell whether anybody is in
    /// it. The AI never gets those words, and a screen that can't say them throws nothing, whatever went wrong, since
    /// the reading would be lost with it.
    /// </summary>
    void ShowPeopleUnknown();

    /// <summary>
    /// Tells the person of the marks of a photo they asked for and have open: that the copy with them is there now,
    /// and what has none. The AI never gets those words. A screen that knows no marks says nothing, and one that can't
    /// say them throws nothing.
    /// </summary>
    void TellFollowed(OpenedPhoto opened)
    {
    }
}
