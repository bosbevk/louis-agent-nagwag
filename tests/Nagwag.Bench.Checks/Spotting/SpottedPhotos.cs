using System.Diagnostics;
using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Spotting;
using Nagwag.Bench.Checks.Messages.Spotting;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Bench.Checks.Spotting;

/// <summary>
/// Has a spotter look at one photo after another, and says of each what it found and how long that took. A photo is
/// told by its file's name alone, never its folder and never what is on it beyond the boxes' kinds and scores.
/// </summary>
/// <param name="spotter">What looks.</param>
/// <param name="screen">Where the person reads it.</param>
public sealed class SpottedPhotos(ISpotter spotter, TextWriter screen)
{
    /// <summary>How long it waits before it asks again, while a look that was given up still runs.</summary>
    private static readonly TimeSpan BetweenAsks = TimeSpan.FromMilliseconds(100);

    /// <summary>After how many photos the memory is told again.</summary>
    private const int BetweenMemory = 100;

    private const long BytesInAMegabyte = 1_000_000;

    /// <summary>
    /// Looks at these files round after round, and says whether every look was one. Only the first round has a line
    /// for each photo; a later one has them for the photos that weren't looked at.
    /// </summary>
    public async Task<EvalVerdict> LookAsync(IReadOnlyList<string> files, int rounds, CancellationToken stopping)
    {
        var times = new List<long>();
        var all = (long)files.Count * rounds;
        try
        {
            await TellMemoryAsync(0);
            for (long number = 1; number <= all; number++)
            {
                var file = files[(int)((number - 1) % files.Count)];
                // Read before its time starts, so a slow disk doesn't count as a slow look.
                var picture = new PictureToRead(await File.ReadAllBytesAsync(file, stopping), Strip: null);
                var (answer, took) = await LookAsync(new PhotoToSpot(number, picture, takenAt: null), stopping);
                if (answer is Spotted) times.Add(took);

                if (number <= files.Count || answer is not Spotted)
                    await screen.WriteLineAsync(Tell(Path.GetFileNameWithoutExtension(file), answer, took));
                if (number % BetweenMemory == 0 || number == all) await TellMemoryAsync(number);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            await screen.WriteLineAsync(MessageText.Format(ChecksUserText.StoppedByHand));
            return EvalVerdict.Unfinished;
        }

        times.Sort();
        var ending = new SpottedAllHoles(times.Count, all, times.ElementAtOrDefault(times.Count / 2),
            times.LastOrDefault());
        await screen.WriteLineAsync(
            MessageText.Format(times.Count > 0 ? SpotterTryText.Ends : SpotterTryText.EndsWithNone, ending));
        return times.Count == all ? EvalVerdict.Passed : EvalVerdict.Unfinished;
    }

    /// <summary>
    /// Says how much memory this program has to itself, and how much of it .NET knows of. What grows beyond that is the
    /// model's own library.
    /// </summary>
    private async Task TellMemoryAsync(long photos)
    {
        // Asked anew each time, since a process keeps the numbers of when it was first asked.
        using var process = Process.GetCurrentProcess();
        var memory = new MemoryHoles(photos, process.PrivateMemorySize64 / BytesInAMegabyte,
            GC.GetTotalMemory(forceFullCollection: false) / BytesInAMegabyte);
        await screen.WriteLineAsync(MessageText.Format(SpotterTryText.Memory, memory));
    }

    /// <summary>
    /// One look and how long it took. A look before it that was given up may still run, and is waited for, since this
    /// photo is to be looked at and not dropped as the chat would.
    /// </summary>
    private async Task<(SpotterAnswer Answer, long Milliseconds)> LookAsync(PhotoToSpot photo,
        CancellationToken stopping)
    {
        while (true)
        {
            var began = Stopwatch.GetTimestamp();
            var answer = await spotter.LookAsync(photo, stopping);
            if (answer is not NotSpotted { Why: SpotterFailure.Busy })
                return (answer, (long)Stopwatch.GetElapsedTime(began).TotalMilliseconds);

            await Task.Delay(BetweenAsks, stopping);
        }
    }

    /// <summary>The line for one photo.</summary>
    private static string Tell(string photo, SpotterAnswer answer, long took)
    {
        if (answer is not Spotted found)
        {
            var not = (NotSpotted)answer;
            // The kind of the fault and never its words, which may hold a path.
            var why = not.Cause is { } cause ? $"{not.Why}, {cause.GetBaseException().GetType().Name}" : $"{not.Why}";
            return MessageText.Format(SpotterTryText.NotSpotted, new PhotoNotSpottedHoles(photo, why, took));
        }

        var holes = new PhotoSpottedHoles(photo, found.Boxes.Count, string.Join(", ", found.Boxes.Select(Name)), took);
        return MessageText.Format((found.Boxes.Count > 0, found.CallsForALook) switch
        {
            (true, true) => SpotterTryText.SpottedSomeAndFaint,
            (true, false) => SpotterTryText.SpottedSome,
            (false, true) => SpotterTryText.SpottedFaint,
            (false, false) => SpotterTryText.Spotted
        }, holes);
    }

    /// <summary>A box's kind and score, with no word of where it is.</summary>
    private static string Name(SpottedBox box) =>
        string.Create(CultureInfo.InvariantCulture, $"{box.Kind.Wire()} {box.Score:0.00}");
}
