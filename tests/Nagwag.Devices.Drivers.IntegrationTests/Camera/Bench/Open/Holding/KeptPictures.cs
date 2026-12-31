using System.Globalization;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Storage.Closing;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Holding;

/// <summary>
/// The few pictures of a hold that somebody asked to keep, one a minute, in a folder nobody else on the machine can
/// read. The newest picture waits here until its minute comes.
/// </summary>
internal sealed class KeptPictures(string folder, TimeProvider clock)
{
    /// <summary>The variable that names the run's own folder.</summary>
    private const string OutVariable = "NAGWAG_BENCH_OUT";

    /// <summary>How far apart the kept ones are.</summary>
    private static readonly TimeSpan Pace = TimeSpan.FromMinutes(1);

    private volatile FeedPicture? _newest;
    private long? _keptAt;
    private int _kept;

    /// <summary>A place for them in the run's folder, which is closed to everybody else first.</summary>
    public static KeptPictures InTheRunsFolder()
    {
        string? run = Environment.GetEnvironmentVariable(OutVariable);
        Assert.That(Directory.Exists(run), $"{OutVariable} names no folder that is there");

        PrivateFolder.Make(Path.GetFullPath(run!));
        var pictures = Directory.CreateDirectory(Path.Combine(run!, "pictures"));
        return new KeptPictures(pictures.FullName, TimeProvider.System);
    }

    /// <summary>Takes note of a picture that has just come. It writes nothing, so it holds up none after it.</summary>
    public void Notice(FeedPicture picture) => _newest = picture;

    /// <summary>Writes the newest one down when a minute has gone by since the last.</summary>
    public void KeepOneIfDue()
    {
        long now = clock.GetTimestamp();
        bool isDue = _keptAt is not { } keptAt || clock.GetElapsedTime(keptAt, now) >= Pace;
        if (!isDue || _newest is not { } picture) return;

        _keptAt = now;
        string name = (++_kept).ToString("000", CultureInfo.InvariantCulture);
        File.WriteAllBytes(Path.Combine(folder, $"{name}.jpg"), picture.Jpeg);
    }
}
