using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Tests.Photos.Asking;

/// <summary>A guard that always lets the camera be asked, and counts its looks.</summary>
internal sealed class FreeGuard : IAskGuard
{
    /// <summary>How often it was asked whether the camera may be.</summary>
    public int Looks { get; private set; }

    /// <inheritdoc />
    public Task<bool> MayAskAsync(CancellationToken ending)
    {
        Looks++;
        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public void NoteAsked()
    {
    }

    /// <inheritdoc />
    public void NoteNoStill()
    {
    }
}
