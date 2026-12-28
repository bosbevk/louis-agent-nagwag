using Nagwag.Packs.Watch.Noticing.Logging;

namespace Nagwag.Packs.Watch.Movements;

/// <summary>
/// What runs beside a chat: the listening to the Eye's two sensors and, where a program wants them, the photos that
/// open by themselves. It stops by itself once another Eye answers than the one the chat opened with.
/// </summary>
public sealed class EventListening : IAsyncDisposable
{
    private readonly LoggedListening _listening;
    private readonly EventPhotos? _photos;

    /// <summary>The end of the listening, which must happen only once whoever asks for it first.</summary>
    private readonly Lazy<Task> _listeningEnd;

    /// <summary>Both of them, running already.</summary>
    /// <param name="listening">The listening.</param>
    /// <param name="photos">The photos its movements bring; none when no photo opens by itself.</param>
    /// <param name="hearAnotherEye">Is told when another Eye answers, before the listening ends.</param>
    internal EventListening(LoggedListening listening, EventPhotos? photos, Action hearAnotherEye)
    {
        _listening = listening;
        _photos = photos;
        _listeningEnd = new Lazy<Task>(() => _listening.DisposeAsync().AsTask());
        if (photos is not null) _ = EndWithAnotherEyeAsync(photos.AnotherEye, hearAnotherEye);
    }

    /// <summary>
    /// While it is quiet no photo opens by itself, not even one that is on its way. The listening goes on, and so does
    /// its log.
    /// </summary>
    public void SetQuiet(bool quiet) => _photos?.SetQuiet(quiet);

    /// <summary>Ends both, side by side. It comes back within about a second, whatever still hangs.</summary>
    public async ValueTask DisposeAsync()
    {
        var photosEnd = _photos is null ? Task.CompletedTask : _photos.DisposeAsync().AsTask();
        await Task.WhenAll(photosEnd, _listeningEnd.Value);
    }

    /// <summary>Ends the listening when another Eye answers, since its movements aren't this chat's.</summary>
    private async Task EndWithAnotherEyeAsync(Task anotherEye, Action hear)
    {
        await anotherEye;
        hear();
        await _listeningEnd.Value;
    }
}
