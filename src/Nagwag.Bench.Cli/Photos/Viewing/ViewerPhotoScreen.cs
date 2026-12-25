using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Photos.Failures;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.Photos.Viewing;

/// <summary>
/// Shows a photo to the person at the terminal: it is kept in the photo folder, and their own picture viewer opens it.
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
        Task.FromResult(Show(photo));

    /// <inheritdoc />
    public void ShowPeopleUnknown()
    {
        try
        {
            notes().WriteLine(MessageText.Format(BenchUserText.PeopleUnknown));
        }
        catch (Exception unwritten) when (unwritten is IOException or ObjectDisposedException)
        {
            // Nobody reads these notes any more. The AI still hears the same of the photo, so only this line is lost.
        }
    }

    /// <summary>Keeps the photo and opens it, and says what went wrong.</summary>
    private string? Show(EyePhoto photo)
    {
        try
        {
            return viewer.TryOpen(photos.Keep(photo)) ? null : MessageText.Format(BenchToolMessage.ViewerDidNotOpen);
        }
        catch (PhotoNotKeptException)
        {
            return MessageText.Format(BenchToolMessage.PhotoNotSaved);
        }
    }
}
