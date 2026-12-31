using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Packs.Watch.Movements.Waking.Offering;

/// <summary>
/// The photos a program opens by itself when the person plainly asks for one, with no AI asked: the newest of the chat,
/// or the newest they were told of with somebody in it.
/// </summary>
public sealed class PhotosAtHand
{
    private readonly PhotoOpener _opener;
    private readonly Func<OfferedPhotos?> _findOffered;
    private readonly bool _keepsForQuestion;

    /// <summary>Those of this chat.</summary>
    /// <param name="opener">What opens a photo, which knows the newest.</param>
    /// <param name="findOffered">Gives the photos the person was told of; none until the waking has begun.</param>
    /// <param name="keepsForQuestion">Whether an opened one may be read again for a question about it.</param>
    internal PhotosAtHand(PhotoOpener opener, Func<OfferedPhotos?> findOffered, bool keepsForQuestion) =>
        (_opener, _findOffered, _keepsForQuestion) = (opener, findOffered, keepsForQuestion);

    /// <summary>The newest photo of the chat and its time, also of nobody; none before the first.</summary>
    public (OfferedPhoto Photo, DateTimeOffset At)? FindNewest() => _opener.Newest.Last is var (photo, at)
        ? (_findOffered()?.FindOffer(photo.Photo) ?? photo, at)
        : null;

    /// <summary>The newest photo the person was told of with somebody in it, and its time; none without one.</summary>
    public (OfferedPhoto Photo, DateTimeOffset At)? FindSomebody() =>
        _findOffered()?.FindSomebody() is { Photo.TakenAt: { } at } photo ? (photo, at) : null;

    /// <summary>Opens this one on the person's screen, and says when it can't be.</summary>
    public Task<OpenedPhoto> OpenAsync(OfferedPhoto photo, CancellationToken cancellationToken) =>
        _opener.OpenAsync(photo.Id, () => photo, cancellationToken, _keepsForQuestion);
}
