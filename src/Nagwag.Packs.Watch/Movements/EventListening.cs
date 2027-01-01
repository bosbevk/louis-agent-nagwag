using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Packs.Watch.Movements;

/// <summary>
/// What runs beside a chat: the listening to the Eye's two sensors and, where a program wants them, the photos that
/// open by themselves or the AI that is woken. It stops by itself once another Eye answers than the one the chat
/// opened with.
/// </summary>
public sealed class EventListening : IAsyncDisposable
{
    private readonly LoggedListening _listening;
    private readonly EventPhotos? _photos;
    private readonly AwakeWatch? _awake;
    private readonly IHeldLines? _lines;
    private readonly Action? _whenOver;

    /// <summary>The end of the listening, which must happen only once whoever asks for it first.</summary>
    private readonly Lazy<Task> _listeningEnd;

    /// <summary>All of them, running already.</summary>
    /// <param name="listening">The listening.</param>
    /// <param name="photos">The photos its movements bring; none when no photo opens by itself.</param>
    /// <param name="hearAnotherEye">Is told when another Eye answers, before the listening ends.</param>
    /// <param name="awake">What wakes the AI for its movements; none when nothing does.</param>
    /// <param name="lines">
    /// The sensors' lines, to tell of quiet here when nothing wakes the AI and so tells them; none otherwise.
    /// </param>
    /// <param name="whenOver">What is left to write down once all of it has ended.</param>
    internal EventListening(LoggedListening listening, EventPhotos? photos, Action hearAnotherEye,
        AwakeWatch? awake = null, IHeldLines? lines = null, Action? whenOver = null)
    {
        _listening = listening;
        _photos = photos;
        _awake = awake;
        _lines = lines;
        _whenOver = whenOver;
        _listeningEnd = new Lazy<Task>(() => _listening.DisposeAsync().AsTask());
        if (photos is not null) _ = EndWithAnotherEyeAsync(photos.AnotherEye, hearAnotherEye);
        if (awake is not null) _ = EndWithAnotherEyeAsync(awake.AnotherEye, hearAnotherEye);
    }

    /// <summary>
    /// While it is quiet no photo opens by itself, not even one that is on its way, and the AI isn't woken. The
    /// listening goes on, and so does its log.
    /// </summary>
    public void SetQuiet(bool quiet)
    {
        _photos?.SetQuiet(quiet);
        _awake?.SetQuiet(quiet);
        _lines?.SetQuiet(quiet);
    }

    /// <summary>
    /// Opens an offered photo on the person's screen, with its marks, as they ask. The Eye is asked for nothing. It
    /// says when that photo can't be opened, and gives none once it was let go.
    /// </summary>
    public async Task<OpenedPhoto?> TryShowKeptAsync(Guid photo, CancellationToken cancellationToken) =>
        _awake?.Offered.Find(photo) is { } offered
            ? await _awake.Offered.TryShowAsync(offered, cancellationToken)
            : null;

    /// <summary>Ends all of it, side by side. It comes back within about a second, whatever still hangs.</summary>
    public async ValueTask DisposeAsync()
    {
        var photosEnd = _photos is null ? Task.CompletedTask : _photos.DisposeAsync().AsTask();
        var awakeEnd = _awake is null ? Task.CompletedTask : _awake.DisposeAsync().AsTask();
        await Task.WhenAll(photosEnd, awakeEnd, _listeningEnd.Value);
        _whenOver?.Invoke();
    }

    /// <summary>Ends the listening when another Eye answers, since its movements aren't this chat's.</summary>
    private async Task EndWithAnotherEyeAsync(Task anotherEye, Action hear)
    {
        await anotherEye;
        hear();
        await _listeningEnd.Value;
    }
}
