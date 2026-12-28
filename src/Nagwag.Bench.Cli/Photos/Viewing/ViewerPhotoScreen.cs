using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Photos.Failures;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.Photos.Viewing;

/// <summary>
/// Shows a photo to the person at the terminal: it is kept in the photo folder, and their own picture viewer opens it.
/// When whoever read the photo couldn't tell whether anybody is in it, it writes them one line that says so.
/// </summary>
/// <remarks>
/// Adapter (Gang of Four): the tool in the watch pack knows only that there is a screen, so a web page can show the
/// same photo by a screen of its own.
/// </remarks>
/// <param name="photos">Where the photo is kept.</param>
/// <param name="viewer">What opens it.</param>
/// <param name="notes">Where the person reads a line beside the chat, asked each time there is one to write.</param>
internal sealed class ViewerPhotoScreen(PhotoFolder photos, IPhotoViewer viewer, Func<TextWriter> notes) : IPhotoScreen
{
    /// <inheritdoc />
    public string? WhyNot() => (viewer.CanOpen, photos.Fault) switch
    {
        (false, _) => MessageText.Format(BenchToolMessage.NotOnWindows),
        (_, KeepingFault.NoPlace) => MessageText.Format(BenchToolMessage.NoPlaceForPhotos),
        (_, not null) => MessageText.Format(BenchToolMessage.PhotoFolderNotPrivate),
        _ => null
    };

    /// <inheritdoc />
    public Task<string?> ShowAsync(EyePhoto photo, CancellationToken cancellationToken) =>
        Task.FromResult(Show(photo, cancellationToken));

    /// <inheritdoc />
    public void ShowPeopleUnknown()
    {
        // Put together first, so a fault in our own words isn't hidden below.
        var line = MessageText.Format(BenchUserText.PeopleUnknown);
        try
        {
            notes().WriteLine(line);
        }
        catch (Exception)
        {
            // Whatever kept it from being written, the AI still hears the same of the photo, so only this line is lost.
        }
    }

    /// <summary>Keeps the photo and opens it, unless it was stopped, and says what went wrong.</summary>
    private string? Show(EyePhoto photo, CancellationToken stop)
    {
        // A window that opens once the chat has ended belongs to nobody, so it is looked at again after the disk, which
        // may have taken its time.
        stop.ThrowIfCancellationRequested();
        try
        {
            var kept = photos.Keep(photo);
            stop.ThrowIfCancellationRequested();
            return viewer.TryOpen(kept) ? null : MessageText.Format(BenchToolMessage.ViewerDidNotOpen);
        }
        catch (PhotoNotKeptException)
        {
            return MessageText.Format(BenchToolMessage.PhotoNotSaved);
        }
    }
}
