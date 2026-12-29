using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Looking.Marking;
using Nagwag.Bench.Checks.Messages.Holes.Looking.Table;
using Nagwag.Bench.Checks.Messages.Looking;

namespace Nagwag.Bench.Checks.Looking.Results;

/// <summary>A run's table, a line for each model with and without the story, and the wrong ones under it.</summary>
public static class LookTable
{
    /// <summary>Writes the table on this screen.</summary>
    public static void Tell(IReadOnlyList<LookResult> calls, TextWriter screen)
    {
        screen.WriteLine();
        screen.WriteLine(MessageText.Format(LookUserText.TableHead));
        foreach (var group in calls.GroupBy(call => (call.Model, call.HasStory)))
            screen.WriteLine(MessageText.Format(LookUserText.TableRow, Row(group.Key.Model, group.Key.HasStory,
                [.. group])));

        var wrong = calls.Where(call => call.Mark == Mark.Wrong).ToList();
        if (wrong.Count == 0) return;
        screen.WriteLine();
        screen.WriteLine(MessageText.Format(LookUserText.WrongOnes));
        foreach (var call in wrong)
        {
            var one = new LookWrongHoles(call.Model, Story(call.HasStory), call.Case, call.Files);
            screen.WriteLine(MessageText.Format(LookUserText.WrongOne, one));
        }
    }

    /// <summary>One line, each part padded to its column.</summary>
    private static LookRowHoles Row(string model, bool hasStory, List<LookResult> calls)
    {
        var seconds = calls.Where(call => call.Mark != Mark.Failed).Select(call => call.Seconds).Order().ToList();
        var middle = seconds.Count == 0 ? 0 : (seconds[(seconds.Count - 1) / 2] + seconds[seconds.Count / 2]) / 2;
        return new LookRowHoles(model.PadRight(19), Story(hasStory).PadRight(8), Of(Mark.Right), Of(Mark.Wrong),
            Of(Mark.Unsure).PadRight(6), Of(Mark.Failed).PadRight(6),
            calls.Sum(call => call.Missing).ToString(CultureInfo.InvariantCulture).PadRight(6),
            calls.Sum(call => call.MadeUp).ToString(CultureInfo.InvariantCulture).PadRight(7),
            Number(middle), Number(seconds.LastOrDefault()),
            string.Create(CultureInfo.InvariantCulture, $"${calls.Sum(call => call.Dollars):0.0000}"));

        string Of(Mark mark) =>
            calls.Count(call => call.Mark == mark).ToString(CultureInfo.InvariantCulture).PadRight(5);
    }

    /// <summary>Seconds, to one decimal.</summary>
    private static string Number(double seconds) => seconds.ToString("0.0", CultureInfo.InvariantCulture).PadRight(7);

    /// <summary>The word for a run with the story or without it.</summary>
    private static string Story(bool hasStory) =>
        MessageText.Format(hasStory ? LookUserText.WithStory : LookUserText.WithoutStory);
}
