using System.Runtime.CompilerServices;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Photos.Failures;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Photos.Showing.Pages;

namespace Nagwag.Bench.Cli.Photos.Viewing;

/// <summary>
/// Shows a photo to the person at the terminal: it is kept in the photo folder, and their own picture viewer opens it.
/// It writes them one line when a photo the AI's answer opened is on their screen, or couldn't be, one when the photo
/// has no strip, and one when whoever read it couldn't tell whether anybody is in it.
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
    /// <summary>The photos whose missing strip the person heard of. It keeps none of them in memory.</summary>
    private readonly ConditionalWeakTable<EyePhoto, object> _toldOfNoStrip = [];

    /// <inheritdoc />
    public string? WhyNot() => (viewer.CanOpen, photos.Fault) switch
    {
        (false, _) => MessageText.Format(BenchToolMessage.NotOnWindows),
        (_, KeepingFault.NoPlace) => MessageText.Format(BenchToolMessage.NoPlaceForPhotos),
        (_, not null) => MessageText.Format(BenchToolMessage.PhotoFolderNotPrivate),
        _ => null
    };

    /// <inheritdoc />
    public Task<string?> ShowAsync(EyePhoto photo, CancellationToken cancellationToken)
    {
        var whyNot = Show(photo, () => photos.Keep(photo), cancellationToken);
        if (!IsInAnAnswer) return Task.FromResult(whyNot);

        // Said of the photo alone. Its copy with the marks has a line of its own.
        if (whyNot is null) Tell(BenchUserText.PhotoOnScreen);
        else Tell(TypedUserText.PhotoNotShown);
        return Task.FromResult(whyNot);
    }

    /// <inheritdoc />
    public Task<bool> TryShowMarkedAsync(EyePhoto photo, ReadOnlyMemory<byte> marked,
        CancellationToken cancellationToken) =>
        Task.FromResult(Show(photo, () => photos.KeepMarked(photo, marked), cancellationToken) is null);

    /// <inheritdoc />
    public Task<bool> TryShowSeveralAsync(IReadOnlyList<PagePhoto> several, CancellationToken cancellationToken)
    {
        var isOpen = WhyNot() is null &&
                     Open(() => photos.KeepPage(PhotoPage.Write(several)), cancellationToken) is null;
        if (IsInAnAnswer) Tell(isOpen ? TypedUserText.PhotosOnScreen : TypedUserText.PhotosNotShown);
        return Task.FromResult(isOpen);
    }

    /// <inheritdoc />
    public void ShowPeopleUnknown() => Tell(BenchUserText.PeopleUnknown);

    /// <inheritdoc />
    public void TellFollowed(OpenedPhoto opened)
    {
        if (OpenedWords.TellFollowed(opened) is { } line) Write(line);
    }

    /// <summary>
    /// The line for a photo with no strip, by what the Eye told of it. Rows we can't believe explain nothing.
    /// </summary>
    private static BenchUserText MissingLineFor(StripOutcome? outcome) => outcome switch
    {
        StripOutcome.NotPutOn => BenchUserText.StripNotPutOn,
        _ => BenchUserText.StripNotExplained
    };

    /// <summary>
    /// Whether an answer of the AI's is being made, which the framework opens a scope for. The program says of a photo
    /// such an answer opens; one it opens by itself has a line of its own.
    /// </summary>
    private static bool IsInAnAnswer => UsageScope.Current is not null;

    /// <summary>Writes the person one line of ours beside the chat.</summary>
    private void Tell<TWords>(TWords words) where TWords : struct, Enum => Write(MessageText.Format(words));

    /// <summary>Writes this line. It was put together before, so a fault in our own words isn't hidden here.</summary>
    private void Write(string line)
    {
        try
        {
            notes().WriteLine(line);
        }
        catch (Exception)
        {
            // Whatever kept it from being written, the photo and what the AI hears are the same, so only this line is
            // lost.
        }
    }

    /// <summary>
    /// Shows this photo, or its copy, and tells of a missing strip. Every photo that opens comes through here, one that
    /// opened by itself too.
    /// </summary>
    /// <returns>What went wrong, or nothing.</returns>
    private string? Show(EyePhoto photo, Func<string> keep, CancellationToken stop)
    {
        var whyNot = Open(keep, stop);
        // Only a photo that really opened is in front of them.
        // Its copy with the marks may open after it, and once is enough.
        // Of a kept one nobody may have noted the strip that is there.
        var lacksStrip = !photo.IsKept && photo.Strip?.IsUnderThePhoto() is not true;
        if (whyNot is null && lacksStrip && _toldOfNoStrip.TryAdd(photo, this))
            Tell(MissingLineFor(photo.Strip?.Outcome));
        return whyNot;
    }

    /// <summary>Keeps the file and opens it, unless it was stopped, and says what went wrong.</summary>
    private string? Open(Func<string> keep, CancellationToken stop)
    {
        // A window that opens once the chat has ended belongs to nobody, so it is looked at again after the disk, which
        // may have taken its time.
        stop.ThrowIfCancellationRequested();
        try
        {
            var kept = keep();
            stop.ThrowIfCancellationRequested();
            return viewer.TryOpen(kept) ? null : MessageText.Format(BenchToolMessage.ViewerDidNotOpen);
        }
        catch (PhotoNotKeptException)
        {
            return MessageText.Format(BenchToolMessage.PhotoNotSaved);
        }
    }
}
