namespace Nagwag.Bench.Cli.Bar;

/// <summary>Where the bar reads how many photos were taken and lost.</summary>
internal interface IPhotoCount
{
    /// <summary>
    /// The count as it stands now. It is read each second from another thread, never waits and never throws.
    /// </summary>
    PhotoTally Read();
}
