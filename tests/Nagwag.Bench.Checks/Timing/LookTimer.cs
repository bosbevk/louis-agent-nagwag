using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Bench.Checks.Timing;

/// <summary>Has a person finder look at the same photos over and over, and times each whole look.</summary>
/// <param name="finder">Who looks.</param>
/// <param name="photos">The photos, one at least.</param>
/// <param name="clock">The steady time.</param>
public sealed class LookTimer(ISpotter finder, IReadOnlyList<PictureToRead> photos, TimeProvider clock)
{
    /// <summary>How far apart the Eye's photos come.</summary>
    public static TimeSpan Pace { get; } = TimeSpan.FromSeconds(0.5);

    /// <summary>How late a look may begin before its photo counts as one that waited.</summary>
    private static readonly TimeSpan StillOnTime = TimeSpan.FromMilliseconds(50);

    private long _number;

    /// <summary>Looks at each photo once, so the timed looks are no first ones.</summary>
    public async Task WarmUpAsync(CancellationToken stopping)
    {
        for (var photo = 0; photo < photos.Count; photo++) await LookAsync(stopping);
    }

    /// <summary>Times one look after the other for this long, with no pause between them.</summary>
    public async Task<LookTimes> TimeInARowAsync(TimeSpan lasts, CancellationToken stopping)
    {
        var began = clock.GetTimestamp();
        var looks = new List<TimeSpan>();
        do looks.Add(await LookAsync(stopping));
        while (clock.GetElapsedTime(began) < lasts);

        return new LookTimes(looks, HadToWait: 0);
    }

    /// <summary>Times looks for this long at photos that come as the Eye's do.</summary>
    public async Task<LookTimes> TimeAtThePaceAsync(TimeSpan lasts, CancellationToken stopping)
    {
        var began = clock.GetTimestamp();
        var looks = new List<TimeSpan>();
        var hadToWait = 0;
        for (var comes = TimeSpan.Zero; comes < lasts; comes += Pace)
        {
            var late = clock.GetElapsedTime(began) - comes;
            if (late < TimeSpan.Zero) await Task.Delay(-late, clock, stopping);
            if (late > StillOnTime) hadToWait++;
            looks.Add(await LookAsync(stopping));
        }

        return new LookTimes(looks, hadToWait);
    }

    /// <summary>One whole look at the next photo, and how long it took.</summary>
    /// <exception cref="InvalidOperationException">The finder didn't look.</exception>
    private async Task<TimeSpan> LookAsync(CancellationToken stopping)
    {
        stopping.ThrowIfCancellationRequested();
        var photo = new PhotoToSpot(++_number, photos[(int)(_number % photos.Count)], takenAt: null);
        var began = clock.GetTimestamp();
        var answer = await finder.LookAsync(photo, stopping);
        var took = clock.GetElapsedTime(began);
        return answer is Spotted ? took : throw new InvalidOperationException();
    }
}
