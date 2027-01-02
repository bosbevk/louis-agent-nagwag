using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Checks.Looks;
using Nagwag.Bench.Checks.Messages.Visits;

namespace Nagwag.Bench.Checks.Visits;

/// <summary>The kept photos a person has played through a visit again, or why none are.</summary>
/// <param name="Files">The photos, in the order they were taken.</param>
/// <param name="Way">Whether each is a visit of its own.</param>
/// <param name="WithPeople">The numbers of the photos that really show somebody.</param>
/// <param name="Results">Where the results go, outside the repository.</param>
/// <param name="WhyNone">Why nothing is played; none when something is.</param>
public sealed record AskedVisits(IReadOnlyList<string> Files, VisitWay Way, IReadOnlySet<int> WithPeople,
    string Results, string? WhyNone = null)
{
    /// <summary>What these words ask for: folder, how many photos, the way, who is in them, where to write.</summary>
    public static AskedVisits From(IReadOnlyList<string> words)
    {
        if (words is not [var folder, var most, var given, var people, var results] ||
            !int.TryParse(most, out var count) || count < 1 ||
            !SettingChoice.TryParse(given, out VisitWay? way) || way is not { } chosen ||
            FindNumbers(people) is not { } withPeople)
            return None(MessageText.Format(VisitsUserText.HowTo));

        // The same refusals as for any private photo: there are some, and none lies in the repository.
        if (AskedPhotos.From(folder) is { WhyNone: { } why }) return None(why);
        if (AskedPhotos.IsInTheRepository(Path.GetFullPath(results)))
            return None(MessageText.Format(VisitsUserText.ResultsInTheRepository));

        // By their numbers, since by their letters the tenth would come before the second.
        var kept = Path.GetFullPath(folder);
        string[] files =
        [
            .. Enumerable.Range(1, count).Select(number => Path.Combine(kept, $"photo-{number}.jpg")).Where(File.Exists)
        ];
        return files.Length == count
            ? new AskedVisits(files, chosen, withPeople, Path.GetFullPath(results))
            : None(MessageText.Format(VisitsUserText.PhotosMissing));

        static AskedVisits None(string why) => new([], VisitWay.Apart, new HashSet<int>(), "", why);
    }

    private static HashSet<int>? FindNumbers(string given)
    {
        if (given.Equals("none", StringComparison.OrdinalIgnoreCase)) return [];

        var numbers = new HashSet<int>();
        foreach (var one in given.Split(','))
        {
            if (!int.TryParse(one, out var number)) return null;
            numbers.Add(number);
        }

        return numbers;
    }
}
