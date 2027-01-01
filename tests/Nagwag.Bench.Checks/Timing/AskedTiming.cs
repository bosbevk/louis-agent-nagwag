using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Looks;
using Nagwag.Bench.Checks.Messages.Timing;
using Nagwag.Bench.Cli.Starting.Sections.Finding;
using Nagwag.Spotter.RfDetr;

namespace Nagwag.Bench.Checks.Timing;

/// <summary>What a person has timed, or why nothing is.</summary>
/// <param name="Photos">The photos that are looked at, over and over.</param>
/// <param name="Model">The folder with the person finder's files.</param>
/// <param name="Threads">The thread counts to time, one after the other.</param>
/// <param name="WhyNone">Why nothing is timed; none when something is.</param>
public sealed record AskedTiming(IReadOnlyList<string> Photos, string Model, IReadOnlyList<int> Threads,
    string? WhyNone = null)
{
    /// <summary>The most photos one run takes, the first by name.</summary>
    public const int MostPhotos = 6;

    /// <summary>The most thread counts one run takes, so each still has enough looks within the minute.</summary>
    private const int MostWays = 3;

    /// <summary>What these words ask for: the photos' folder, the finder's, and the thread counts or none.</summary>
    public static AskedTiming From(IReadOnlyList<string> words)
    {
        if (words is not ([_, _] or [_, _, _]) || words.Any(string.IsNullOrWhiteSpace) ||
            FindThreads(words.ElementAtOrDefault(2)) is not { } threads)
            return None(MessageText.Format(TimingUserText.HowTo));

        // The same refusals as for any private photo: there are some, and none lies in the repository.
        var photos = AskedPhotos.From(words[0]);
        if (photos.WhyNone is { } why) return None(why);

        var model = Path.GetFullPath(words[1]);
        return Directory.Exists(model)
            ? new AskedTiming([.. photos.Files.Take(MostPhotos)], model, threads)
            : None(MessageText.Format(TimingUserText.NoModelFolder));

        static AskedTiming None(string why) => new([], "", [], why);
    }

    /// <summary>The thread counts in this word, the finder's own without a word; none when it has others.</summary>
    private static IReadOnlyList<int>? FindThreads(string? word)
    {
        if (word is null) return [new RfDetrLimits().Threads];

        var threads = new List<int>();
        foreach (var one in word.Split(','))
        {
            if (!int.TryParse(one, NumberStyles.None, CultureInfo.InvariantCulture, out var count) ||
                !SpotterRanges.Threads.Allows(count) || threads.Contains(count))
                return null;
            threads.Add(count);
        }

        return threads.Count <= MostWays ? threads : null;
    }
}
