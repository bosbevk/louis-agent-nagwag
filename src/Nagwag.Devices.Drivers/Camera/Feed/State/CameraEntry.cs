namespace Nagwag.Devices.Drivers.Camera.Feed.State;

/// <summary>
/// How a proof or an opening gets in: it waits on a run of the camera, it first waits for something to end, or, with
/// neither, the module is its own for one single still.
/// </summary>
internal sealed record CameraEntry
{
    /// <summary>One of the three below.</summary>
    private CameraEntry()
    {
    }

    /// <summary>The module is the caller's for one single still, since the camera may not be opened now.</summary>
    public static CameraEntry SingleStill { get; } = new();

    /// <summary>The run it waits on, with that wait.</summary>
    public (FeedRun Run, PictureWait Wait)? Joined { get; private init; }

    /// <summary>What must end before it may ask again.</summary>
    public Task? InTheWay { get; private init; }

    /// <summary>It waits on this run.</summary>
    public static CameraEntry Join(FeedRun run, PictureWait wait) => new() { Joined = (run, wait) };

    /// <summary>It asks again once this has ended.</summary>
    public static CameraEntry WaitUntil(Task ended) => new() { InTheWay = ended };
}
