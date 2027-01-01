using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Messages.Holes.Timing;
using Nagwag.Bench.Checks.Messages.Timing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Bench.Checks.Timing;

/// <summary>
/// Times a person finder's whole look at a person's own photos, in a row and at the Eye's pace, in about a minute. The
/// photos are only read: none is kept, sent or named.
/// </summary>
/// <param name="screen">Where the person reads how it goes.</param>
/// <param name="makeAsync">Makes the finder with so many threads. What it makes is let go here.</param>
/// <param name="isEyeThere">Whether the chat with an Eye runs, which nothing may slow down.</param>
/// <param name="clock">The steady time.</param>
public sealed class TimingRun(TextWriter screen, Func<int, CancellationToken, Task<ISpotter>> makeAsync,
    Func<bool> isEyeThere, TimeProvider clock)
{
    /// <summary>How long all the timed looks take together, which leaves some of the minute for the loading.</summary>
    public static TimeSpan Lasts { get; } = TimeSpan.FromSeconds(50);

    /// <summary>Times what was asked for, and says whether all of it was.</summary>
    public async Task<EvalVerdict> RunAsync(AskedTiming asked, CancellationToken stopping)
    {
        // Two rows of looks for each thread count, and the first one's again.
        var share = Lasts / (asked.Threads.Count * 2 + 1);
        try
        {
            if (isEyeThere()) return Stop(TimingUserText.EyeRuns);

            var photos = new List<PictureToRead>();
            foreach (var file in asked.Photos)
                photos.Add(new PictureToRead(await File.ReadAllBytesAsync(file, stopping), Strip: null));
            var starts = new TimingStartsHoles(photos.Count);
            Say(MessageText.Format(TimingUserText.Starts, starts));

            foreach (var threads in asked.Threads)
                if (!await TimeAsync(threads, photos, share, isAgain: false, stopping))
                    return Stop(TimingUserText.EyeRuns);

            // The first once more: when it got slower, the computer did, and the rows can't be set side by side.
            return await TimeAsync(asked.Threads[0], photos, share, isAgain: true, stopping)
                ? EvalVerdict.Passed
                : Stop(TimingUserText.EyeRuns);
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            return Stop(TimingUserText.Stopped);
        }
        catch (PinnedFileException refused)
        {
            var file = refused.FileName ?? MessageText.Template(TimingUserText.NoOneFile);
            var why = new FilesRefusedHoles(file, refused.Fault.Wire());
            return Stop(TimingUserText.FilesRefused, why);
        }
        catch (Exception fault)
        {
            // By its kind alone, since its own words may name a person's folder.
            var kind = new NotLookedHoles(fault.GetType().Name);
            return Stop(TimingUserText.NotLooked, kind);
        }
    }

    /// <summary>Times one thread count, and says what came of it. Whether no Eye was there.</summary>
    private async Task<bool> TimeAsync(int threads, IReadOnlyList<PictureToRead> photos, TimeSpan share, bool isAgain,
        CancellationToken stopping)
    {
        if (isEyeThere()) return false;

        var finder = await makeAsync(threads, stopping);
        await using var lettingGo = finder as IAsyncDisposable;
        var timer = new LookTimer(finder, photos, clock);
        await timer.WarmUpAsync(stopping);
        var inARow = isAgain ? TimingUserText.InARowAgain : TimingUserText.InARow;
        await TellAsync(threads, _ => MessageText.Template(inARow), () => timer.TimeInARowAsync(share, stopping));
        if (isAgain) return true;
        if (isEyeThere()) return false;

        await TellAsync(threads, TellWaits, () => timer.TimeAtThePaceAsync(share, stopping));
        return true;

        static string TellWaits(LookTimes times)
        {
            var waited = new AtThePaceHoles(times.HadToWait);
            return MessageText.Format(TimingUserText.AtThePace, waited);
        }
    }

    /// <summary>Times one row of looks, and writes its line.</summary>
    private async Task TellAsync(int threads, Func<LookTimes, string> tellHow, Func<Task<LookTimes>> timeAsync)
    {
        var (before, began) = (ProcessorUse.Read(), clock.GetTimestamp());
        var times = await timeAsync();
        var (own, others) = ProcessorUse.Read().CoresSince(before, clock.GetElapsedTime(began));
        var timed = new RowTimedHoles(threads, tellHow(times), times.Looks.Count, Tell(times.Within(0.5)),
            Tell(times.Within(0.95)), Tell(times.Within(1)), TellCores(own), TellCores(others));
        Say(MessageText.Format(TimingUserText.RowTimed, timed));

        static long Tell(TimeSpan time) => (long)Math.Round(time.TotalMilliseconds);
        static string TellCores(double cores) => cores.ToString("0.0", CultureInfo.InvariantCulture);
    }

    private void Say(string line) => screen.WriteLine(line);

    /// <summary>Says why it ends early.</summary>
    private EvalVerdict Stop(TimingUserText why, object? holes = null)
    {
        Say(holes is null ? MessageText.Format(why) : MessageText.Format(why, holes));
        return EvalVerdict.Unfinished;
    }
}
