namespace Nagwag.Bench.Cli.Bar;

/// <summary>Stands where nothing counts the photos: none taken, none lost, so the bar says nothing of them.</summary>
internal sealed class NoPhotoCount : IPhotoCount
{
    /// <inheritdoc />
    public PhotoTally Read() => default;
}
