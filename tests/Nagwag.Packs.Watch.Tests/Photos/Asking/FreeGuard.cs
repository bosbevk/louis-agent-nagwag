using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Tests.Photos.Asking;

/// <summary>A guard that always lets the camera be asked.</summary>
internal sealed class FreeGuard : IAskGuard
{
    /// <inheritdoc />
    public Task<bool> MayAskAsync(CancellationToken ending) => Task.FromResult(true);

    /// <inheritdoc />
    public void NoteAsked()
    {
    }

    /// <inheritdoc />
    public void NoteNoStill()
    {
    }
}
