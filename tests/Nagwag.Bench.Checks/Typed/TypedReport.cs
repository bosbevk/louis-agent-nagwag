using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Typed.Lines;
using Nagwag.Bench.Checks.Messages.Holes.Typed.Runs;
using Nagwag.Bench.Checks.Messages.Holes.Typed.Stops;
using Nagwag.Bench.Checks.Typed.Screen;

namespace Nagwag.Bench.Checks.Typed;

/// <summary>Tells the person how the typed lines go, on this screen, and what they came to.</summary>
/// <param name="screen">Where it is told.</param>
/// <param name="lines">How many lines there are to type.</param>
public sealed class TypedReport(TextWriter screen, int lines)
{
    private int _judged;
    private int _wrong;
    private bool _started;
    private bool _toldTheCost;

    /// <summary>Says that the chat is open, what will be typed into it, and how long a line may take.</summary>
    public void TellStart(TimeSpan perLine)
    {
        _started = true;
        var starting = new TypingStartsHoles(lines, perLine.TotalSeconds);
        screen.WriteLine(MessageText.Format(TypedUserText.TypingStarts, starting));
        screen.WriteLine();
    }

    /// <summary>
    /// Says how a line went, and of one that went wrong what was wrong with it and all the screen showed.
    /// </summary>
    public void TellLine(string line, ScreenTurn turn, IReadOnlyList<string> misses)
    {
        _judged++;
        if (misses.Count == 0)
        {
            var right = new LineRightHoles(_judged, lines, line);
            screen.WriteLine(MessageText.Format(TypedUserText.LineRight, right));
            return;
        }

        _wrong++;
        var wrong = new LineWrongHoles(_judged, lines, line);
        screen.WriteLine(MessageText.Format(TypedUserText.LineWrong, wrong));
        foreach (var miss in misses)
        {
            var told = new MissHoles(miss);
            screen.WriteLine(MessageText.Format(TypedUserText.Miss, told));
        }

        var shown = new ScreenShownHoles(turn.Text.Trim());
        screen.WriteLine(MessageText.Format(TypedUserText.ScreenShown, shown));
    }

    /// <summary>Passes on what the command line itself says the chat cost.</summary>
    public void TellCost(ScreenTurn usage)
    {
        _toldTheCost = true;
        screen.WriteLine();
        screen.WriteLine(usage.Words);
    }

    /// <summary>Names a command line that didn't end, so the person can end it.</summary>
    public void TellStillRuns(int id)
    {
        var left = new StillRunsHoles(id);
        screen.WriteLine(MessageText.Format(TypedUserText.StillRuns, left));
    }

    /// <summary>
    /// Says what the run came to and gives it back. When something stopped it, that is why it is no pass and no fail.
    /// </summary>
    public EvalVerdict TellEnd(string? stopped)
    {
        screen.WriteLine();
        if (_started && !_toldTheCost) screen.WriteLine(MessageText.Format(TypedUserText.CostNotShown));
        if (stopped is not null) return TellStoppedShort(stopped);

        return _wrong == 0 ? TellAllRight() : TellSomeWrong();
    }

    /// <summary>How far it came, and what stopped it.</summary>
    private EvalVerdict TellStoppedShort(string reason)
    {
        var stopped = new StoppedShortHoles(_judged, reason);
        screen.WriteLine(MessageText.Format(TypedUserText.StoppedShort, stopped));
        return EvalVerdict.Unfinished;
    }

    /// <summary>Nothing was wrong with any line.</summary>
    private EvalVerdict TellAllRight()
    {
        var right = new AllRightHoles(lines);
        screen.WriteLine(MessageText.Format(TypedUserText.AllRight, right));
        return EvalVerdict.Passed;
    }

    /// <summary>How many lines went wrong.</summary>
    private EvalVerdict TellSomeWrong()
    {
        var wrong = new SomeWrongHoles(_wrong, lines);
        screen.WriteLine(MessageText.Format(TypedUserText.SomeWrong, wrong));
        return EvalVerdict.Missed;
    }
}
