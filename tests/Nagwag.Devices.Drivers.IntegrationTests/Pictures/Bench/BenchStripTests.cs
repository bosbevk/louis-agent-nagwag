using System.Diagnostics;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Storage.Closing;

namespace Nagwag.Devices.Drivers.IntegrationTests.Pictures.Bench;

/// <summary>
/// The Eye's strip under real photos of its camera, on whatever computer this runs on. It drives no part and opens no
/// camera, so it asks no gate: it runs for whoever names a folder of photos, and is Ignored everywhere else.
/// </summary>
[Category("Integration")]
[Category("Bench")]
public sealed class BenchStripTests
{
    private const string PhotosVariable = "NAGWAG_BENCH_PHOTOS";
    private const string OutVariable = "NAGWAG_BENCH_OUT";
    private const string CaseId = "strip";
    private const string Count = "count";
    private const string Kibibytes = "KiB";

    /// <summary>The longest the first drawing may take under a usual photo, in milliseconds.</summary>
    private const decimal LongestFirst = 1500;

    /// <summary>The most memory one drawing under a usual photo may add to the program's own.</summary>
    private const decimal MostMoreKibibytes = 12 * 1024;

    /// <summary>How long the photos may take together before the case ends itself.</summary>
    private static readonly TimeSpan LongestRun = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Every photo gets its strip and keeps its own data, the first in time and each within the memory. A photo goes by
    /// its number alone, since its file's name may tell when it was taken.
    /// </summary>
    [Test]
    public void EveryPhoto_GetsItsStrip()
    {
        var photos = FindPhotos();
        var strips = MakePrivateFolder();
        using var stop = new CancellationTokenSource(LongestRun);

        BenchMeasurements.ForTheRun.Append(Row(0, "photos", Count, photos.Length));
        var failed = new List<string>();
        for (var number = 1; number <= photos.Length; number++)
        {
            // Each photo's rows are written down before the next begins, so a run cut short keeps what it had.
            foreach (var row in TryOne(number, photos[number - 1], strips, stop.Token))
            {
                BenchMeasurements.ForTheRun.Append(row);
                if (row.Verdict == BenchVerdict.Failed)
                    failed.Add($"photo {number}: {row.Instrument} {row.Observed} {row.Unit}, not {row.Expected}");
            }
        }

        Assert.That(failed, Is.Empty);
    }

    /// <summary>Puts a strip under one photo, keeps the picture, and gives what was measured on the way.</summary>
    private static IReadOnlyList<MeasurementRow> TryOne(int number, string file, string strips, CancellationToken token)
    {
        var photo = File.ReadAllBytes(file);
        var memory = ProcessMemory.StartMeasuring();
        var since = Stopwatch.GetTimestamp();
        PaintedStrip painted;
        try
        {
            painted = TrialStrip.PutUnder(photo, token);
        }
        catch (UnknownPhotoException)
        {
            return [Row(number, "joined", Count, 0, expected: 1, BenchVerdict.Failed)];
        }

        // All are read before the picture is looked at, since the looking takes time and memory of its own.
        var took = Math.Round((decimal)Stopwatch.GetElapsedTime(since).TotalMilliseconds, 1);
        var allocated = memory.ReadAllocatedKibibytes();
        var more = memory.FindMostMoreKibibytes();

        var isKept = TrialStrip.KeepsThePhoto(photo, painted, token);
        using (var picture = File.Create(Path.Combine(strips, $"{number:00}.jpg")))
            picture.Write(painted.Jpeg.Span);

        // Only the first drawing finds nothing ready, so it alone is held to a time.
        decimal? longest = number == 1 ? LongestFirst : null;
        return
        [
            Row(number, "joined", Count, 1, expected: 1, BenchVerdict.Passed),
            Row(number, "photo rows", "rows", painted.PhotoRows),
            Row(number, "strip rows", "rows", painted.StripRows),
            Row(number, "photo", "bytes", photo.Length),
            Row(number, "picture", "bytes", painted.Jpeg.Length),
            Row(number, "drawing", "ms", took, longest, Judge(took, longest, painted)),
            Row(number, "memory at most", Kibibytes, more, MostMoreKibibytes, Judge(more, MostMoreKibibytes, painted)),
            Row(number, "allocated", Kibibytes, allocated),
            Row(number, "photo data kept", Count, isKept ? 1 : 0, expected: 1,
                isKept ? BenchVerdict.Passed : BenchVerdict.Failed)
        ];
    }

    /// <summary>
    /// What this number comes to beside the most it may be. A photo larger than the usual one that takes more says
    /// nothing of the usual one, so that settles nothing.
    /// </summary>
    private static BenchVerdict? Judge(decimal? observed, decimal? most, PaintedStrip painted)
    {
        if (observed is null || most is null) return null;
        if (observed <= most) return BenchVerdict.Passed;

        return painted.PhotoRows > TrialStrip.UsualRows ? BenchVerdict.Inconclusive : BenchVerdict.Failed;
    }

    /// <summary>One number of this photo's, 0 for the run's own.</summary>
    private static MeasurementRow Row(int number, string instrument, string unit, decimal? observed,
        decimal? expected = null, BenchVerdict? verdict = null) =>
        new(CaseId, number, DateTimeOffset.UtcNow, instrument, unit)
        {
            Expected = expected,
            Observed = observed,
            Verdict = verdict
        };

    /// <summary>The photos of the folder that was named. With none named the case ends here, Ignored.</summary>
    private static string[] FindPhotos()
    {
        var folder = Environment.GetEnvironmentVariable(PhotosVariable);
        if (string.IsNullOrWhiteSpace(folder))
            Assert.Ignore($"{PhotosVariable} names no folder of photos, so there is nothing to put a strip under");

        string[] photos = Directory.Exists(folder)
            ? [.. Directory.GetFiles(folder, "*.jpg").Order(StringComparer.Ordinal)]
            : [];
        Assert.That(photos, Is.Not.Empty, $"the folder in {PhotosVariable} holds no photo");
        return photos;
    }

    /// <summary>Closes the run's folder to everybody but its owner, and makes one in it for the pictures.</summary>
    private static string MakePrivateFolder()
    {
        var folder = Environment.GetEnvironmentVariable(OutVariable);
        Assert.That(Directory.Exists(folder), $"{OutVariable} names no folder that is there");

        PrivateFolder.Make(Path.GetFullPath(folder!));
        return Directory.CreateDirectory(Path.Combine(folder!, "strips")).FullName;
    }
}
