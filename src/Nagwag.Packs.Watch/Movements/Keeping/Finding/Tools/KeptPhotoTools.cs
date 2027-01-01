using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Abstractions.Tools;
using Nagwag.Packs.Watch.Messages.EventTool;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;

/// <summary>
/// The tool that opens kept photos on the person's own screen, found by when they were taken and what was read on them.
/// The AI hears which ones and what fits, and never gets a picture.
/// </summary>
/// <param name="findPictures">Gives the kept photos; none where nothing is kept.</param>
/// <param name="opener">What opens them, the same one as for every other photo of the chat.</param>
/// <param name="findMessage">
/// Which message of the person's is being answered; none when nobody says. One message opens the same photos once.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class KeptPhotoTools(Func<IKeptPictures?> findPictures, PhotoOpener opener, Func<string?> findMessage)
{
    /// <summary>Held while photos are opened, since a model may ask for the same ones twice at once.</summary>
    private readonly SemaphoreSlim _opening = new(1, 1);

    private readonly OncePerMessage _opened = new(findMessage);

    /// <summary>Whether this chat allows a question about a photo once it is opened.</summary>
    internal bool KeepForQuestion { get; init; }

    /// <summary>The time, and the person's own day, for "today" and "last night".</summary>
    internal TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>What looks at a photo that the person finder gave no answer for; none where no finder is.</summary>
    internal LateLook? Late { get; init; }

    // The method's name is the tool's, and the AI knows it by that, so it has no Async at its end.

    /// <summary>Opens the kept photos that fit, or says why there are none.</summary>
    [Description("""
        Opens kept photos on the person's screen, also from before this chat, and tells you which. Call it at once for
        "show me all pictures of the one with the blue shirt", or for one photo by its event and number. It needs no day
        or time. No new picture is taken.
        """)]
    [ToolEffect(ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    public async Task<string> ShowKeptPhotos(
        [Description("As in FindEvents, of what was seen. Leave it out for every photo of that time.")]
        string[]? words = null,
        [Description("As in FindEvents.")]
        string day = "",
        [Description("As in FindEvents.")]
        string from = "",
        [Description("As in FindEvents.")]
        string to = "",
        [Description("True leaves out somebody who may not be a person.")]
        bool onlySure = false,
        [Description("An event's name, for its photos alone.")]
        string eventName = "",
        [Description("One photo's number in that event.")]
        int number = 0, CancellationToken cancellationToken = default)
    {
        if (findPictures() is not { } pictures) return MessageText.Format(EventToolMessage.NothingKept);
        var now = Clock.GetLocalNow().DateTime;
        if (!EventSearch.TryParse((day, from, to), words ?? [], PeopleWanted.Any, now, out var what))
            return MessageText.Format(EventToolMessage.NoSuchTime);
        // A number says nothing without its event.
        if (number != 0 && string.IsNullOrWhiteSpace(eventName))
            return MessageText.Format(KeptPhotoMessage.NoSuchPhoto);
        // One photo by its number goes by no words at all.
        if (number != 0) return await ShowAsync(pictures, PhotoSearch.ForOne(eventName, number), cancellationToken);
        if (what.IsOnlyOfOrigin) return MessageText.Format(EventToolMessage.ByClothesOnly);

        var search = new PhotoSearch(what.InItsMinute(), onlySure, eventName.Trim());
        return LeftOutWords.AddTo(await ShowAsync(pictures, search, cancellationToken), what);
    }

    /// <summary>Opens what fits, once for each message of the person's.</summary>
    private async Task<string> ShowAsync(IKeptPictures pictures, PhotoSearch search, CancellationToken stop)
    {
        await _opening.WaitAsync(stop);
        try
        {
            // On a thread of its own, since a slow disk would hold up the chat.
            var found = await Task.Run(() => pictures.Find(search, stop), stop);
            var how = KeptPhotoMessage.Opened;
            // Whoever names the time means what was taken then, also when a model put it in other words.
            if (found.Photos.Count == 0 && search.What is { IsShort: true, Words.Count: > 0 })
            {
                var then = search with { What = search.What with { Words = [] } };
                (found, how) = (await Task.Run(() => pictures.Find(then, stop), stop), KeptPhotoMessage.OpenedByTime);
            }

            if (found.Photos.Count == 0)
            {
                var near = await Task.Run(FindNear, stop);
                return near is null
                    ? KeptPhotoWords.TellNone(found, isForOne: search.Number != 0)
                    : KeptPhotoWords.Tell(KeptPhotoMessage.Near, near);
            }

            found = found with { OtherNames = search.What.ListByOtherNames(found.Photos.Select(one => one.Words)) };
            var which = string.Join('\n', found.Photos.Select(photo => photo.TellWhich()));
            if (_opened.Has(which)) return KeptPhotoWords.Tell(KeptPhotoMessage.OpenAlready, found);

            var photos = Late is null ? found.Photos : await Late.LookAsync(found.Photos, pictures, stop);
            var shown = await OpenAsync(photos, stop);
            // Those that didn't open may be asked for again.
            if (shown is ShownPhoto.NotShown) return KeptPhotoWords.Tell(KeptPhotoMessage.NotOpened, found);

            _opened.Note(which);
            var told = KeptPhotoWords.Tell(how, found);
            return shown is ShownPhoto.Shown
                ? told
                : $"{told}\n{MessageText.Format(KeptPhotoMessage.SomebodyUnmarked)}";
        }
        finally
        {
            _opening.Release();
        }

        // What fits in part, the nearest there is. None of it opens, since they asked for something else.
        FoundPhotos? FindNear() => search.What.Loosen()
            .Select(looser => pictures.Find(search with { What = looser }, stop))
            .FirstOrDefault(some => some.Photos.Count > 0);
    }

    /// <summary>One photo opens as any other does, and several together on one page, each with its boxes.</summary>
    private async Task<ShownPhoto> OpenAsync(IReadOnlyList<FoundPhoto> photos, CancellationToken stop)
    {
        if (photos is not [var one])
        {
            var page = photos.Select(photo => (photo.ToOffer(), photo.TellWhich())).ToList();
            return await opener.TryOpenSeveralAsync(page, stop) ? ShownPhoto.Shown : ShownPhoto.NotShown;
        }

        var offer = one.ToOffer();
        return (await opener.OpenAsync(offer.Id, () => offer, stop, KeepForQuestion, isOfThisChat: false)).How;
    }
}
