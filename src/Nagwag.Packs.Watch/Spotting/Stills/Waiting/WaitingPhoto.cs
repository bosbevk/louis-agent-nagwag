using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Spotting.Stills.Waiting;

/// <summary>One photo that waits for the person finder, in memory or as the name of its file.</summary>
/// <param name="photo">The photo.</param>
/// <param name="visit">The visit it came in, whose news it may be.</param>
/// <param name="count">Where it is counted.</param>
/// <param name="cameAt">When it came, on the steady clock.</param>
internal sealed class WaitingPhoto(EyePhoto photo, int visit, FinderCount count, long cameAt)
{
    private string? _file;

    /// <summary>The photo, without its picture once that is on the disk alone.</summary>
    public EyePhoto Photo { get; private set; } = photo;

    /// <summary>The visit it came in.</summary>
    public int Visit => visit;

    /// <summary>Where it is counted.</summary>
    public FinderCount Count => count;

    /// <summary>When it came, on the steady clock.</summary>
    public long CameAt => cameAt;

    /// <summary>How often it was tried in vain.</summary>
    public int Tries { get; set; }

    /// <summary>How often the finder was too slow for it, which puts it behind the others.</summary>
    public int TimesTooSlow { get; set; }

    /// <summary>Whether its picture is in memory.</summary>
    public bool IsInMemory => _file is null;

    /// <summary>Lets go of the picture, which this file has.</summary>
    public void HoldOnlyItsFile(string file) => (_file, Photo) = (file, Photo with { Jpeg = default });

    /// <summary>The whole photo; none when its file can't be read any more.</summary>
    public async Task<EyePhoto?> ReadAsync()
    {
        if (_file is not { } file) return Photo;

        try
        {
            return Photo with { Jpeg = await File.ReadAllBytesAsync(file).ConfigureAwait(false) };
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // It was cleared away meanwhile, so nobody can look at it.
            return null;
        }
    }
}
