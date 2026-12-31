using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Scenes;
using Nagwag.Bench.Checks.Messages.Scenes;
using Nagwag.Bench.Checks.Scenes.Asking;
using Nagwag.Bench.Checks.Scenes.Kept;

namespace Nagwag.Bench.Checks.Scenes.Telling;

/// <summary>One model's kept answers to each form and to any two, side by side, a table for each measure.</summary>
public static class TrialMatrix
{
    /// <summary>How wide a column is.</summary>
    private const int Width = 9;

    private static readonly AskedForm[] Alone = [AskedForm.Text, AskedForm.Json, AskedForm.Svg];

    /// <summary>The tables, from the trials kept in this folder.</summary>
    public static string Tell(SceneModel asked, string folder)
    {
        TrialPlan[] plans = [TrialPlan.EachForm, .. TrialPlan.Pairs];
        var cells = plans.SelectMany(plan => ListCells(plan, new TrialFile(Path.Combine(folder, plan.FileOf(asked)))))
            .ToDictionary(cell => cell.Tally.Form);
        var heading = new TrialModelHoles(asked.Name);
        return string.Join("\n\n",
        [
            MessageText.Format(SceneMatrixText.Heading, heading),
            TellTable(SceneMatrixText.Right, tally => Write(tally.Right)),
            TellTable(SceneMatrixText.WrongEndings, tally => Write(tally.WrongEndings)),
            TellTable(SceneMatrixText.MaybeToldAsSure, tally => Write(tally.MaybeToldAsSure)),
            TellTable(SceneMatrixText.Words, tally => Write(tally.Words, "0.0")),
            TellTable(SceneMatrixText.Seconds, tally => Write(tally.Seconds, "0.0")),
            TellTable(SceneMatrixText.Usd, tally => Write(tally.Usd, "0.0000"))
        ]);

        string TellTable(SceneMatrixText measure, Func<FormTallyHoles, string> read) => string.Join('\n',
        [
            MessageText.Format(measure),
            TellRow("", Alone.Select(second => $"{second.Name} ")),
            .. Alone.Select(first => TellRow(first.Name,
                Alone.Select(second => cells[NameOf(first, second)].Tell(read))))
        ]);
    }

    private static IEnumerable<Cell> ListCells(TrialPlan plan, TrialFile kept)
    {
        var answers = kept.Answers;
        return plan.Forms.Select(form =>
            new Cell(TrialReport.Tally(form, plan, answers), plan.Asks.Count(ask => ask.Form == form)));
    }

    private static string NameOf(AskedForm first, AskedForm second) =>
        first == second ? first.Name : $"{first.Name}+{second.Name}";

    private static string TellRow(string first, IEnumerable<string> cells) =>
        string.Concat(cells.Select(cell => cell.PadLeft(Width)).Prepend($"  {first,-4}")).TrimEnd();

    private static string Write(IFormattable number, string? format = null) =>
        number.ToString(format, CultureInfo.InvariantCulture);

    /// <summary>What one form came to, and how many questions it has.</summary>
    private sealed record Cell(FormTallyHoles Tally, int Questions)
    {
        /// <summary>One number of it, with a star while answers are missing.</summary>
        public string Tell(Func<FormTallyHoles, string> read) => Tally.Answers switch
        {
            0 => "- ",
            var some when some < Questions => $"{read(Tally)}*",
            _ => $"{read(Tally)} "
        };
    }
}
