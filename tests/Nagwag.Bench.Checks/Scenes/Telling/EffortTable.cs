using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Core.Config.Choices;
using Nagwag.Bench.Checks.Messages.Holes.Scenes;
using Nagwag.Bench.Checks.Messages.Holes.Scenes.Matrix;
using Nagwag.Bench.Checks.Messages.Scenes;
using Nagwag.Bench.Checks.Scenes.Asking;
using Nagwag.Bench.Checks.Scenes.Kept;

namespace Nagwag.Bench.Checks.Scenes.Telling;

/// <summary>
/// The kept answers to one form with another effort, beside those the model gave to the same questions with its usual
/// one.
/// </summary>
public static class EffortTable
{
    /// <summary>How wide the column with the measures is.</summary>
    private const int MeasureWidth = 22;

    /// <summary>How wide a column of numbers is.</summary>
    private const int Width = 9;

    /// <summary>The table, from the trials kept in this folder.</summary>
    /// <param name="plan">The trial of one form with another effort.</param>
    /// <param name="other">That effort.</param>
    /// <param name="asked">The model.</param>
    /// <param name="folder">Where the trials are kept.</param>
    public static string Tell(TrialPlan plan, ThinkingEffort other, SceneModel asked, string folder)
    {
        var form = plan.Forms[0];
        FormTallyHoles[] tallies = [Tally(plan), Tally(TrialPlan.EachForm)];
        var heading = new EffortHeadingHoles(asked.Name, form.Name);
        return string.Join('\n',
        [
            MessageText.Format(SceneMatrixText.EffortHeading, heading),
            TellRow("", [other.Wire(), asked.Effort.Wire()]),
            TellMeasure(SceneMatrixText.Answers, tally => Write(tally.Answers)),
            TellMeasure(SceneMatrixText.Right, tally => Write(tally.Right)),
            TellMeasure(SceneMatrixText.WrongEndings, tally => Write(tally.WrongEndings)),
            TellMeasure(SceneMatrixText.MaybeToldAsSure, tally => Write(tally.MaybeToldAsSure)),
            TellMeasure(SceneMatrixText.Words, tally => Write(tally.Words, "0.0")),
            TellMeasure(SceneMatrixText.Seconds, tally => Write(tally.Seconds, "0.0")),
            TellMeasure(SceneMatrixText.TokensOut, tally => Write(tally.TokensOut)),
            TellMeasure(SceneMatrixText.Usd, tally => Write(tally.Usd, "0.0000"))
        ]);

        FormTallyHoles Tally(TrialPlan from) =>
            TrialReport.Tally(form, from, new TrialFile(Path.Combine(folder, from.FileOf(asked))).Answers);

        string TellMeasure(SceneMatrixText measure, Func<FormTallyHoles, string> read) =>
            TellRow(MessageText.Format(measure), tallies.Select(read));
    }

    private static string TellRow(string first, IEnumerable<string> cells) =>
        string.Concat(cells.Select(cell => cell.PadLeft(Width)).Prepend(first.PadRight(MeasureWidth)));

    private static string Write(IFormattable number, string? format = null) =>
        number.ToString(format, CultureInfo.InvariantCulture);
}
