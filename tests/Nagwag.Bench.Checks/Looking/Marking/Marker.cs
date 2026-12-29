using System.ComponentModel;
using Nagwag.Bench.Checks.Looking.Asking;
using Nagwag.Bench.Checks.Looking.Cases;

namespace Nagwag.Bench.Checks.Looking.Marking;

/// <summary>Marks an answer against what is true, in code alone.</summary>
public static class Marker
{
    /// <summary>A required step weighs more than any number of optional ones, so it is matched first.</summary>
    private const int Required = 1_000;

    /// <summary>The mark of this answer to this call.</summary>
    public static CallMark Of(PlannedCall call, LookAnswer answer) => call.Case.Kind switch
    {
        LookKind.Same => new CallMark(Same(call.Asked.IsManOne, answer.People)),
        LookKind.Count => new CallMark(Count(call.Case.People, answer.People)),
        LookKind.Doing => Doing(call.Case.Steps, answer.Steps),
        _ => throw new InvalidEnumArgumentException(nameof(call), (int)call.Case.Kind, typeof(LookKind))
    };

    /// <summary>Whom the one person listed looks like; a second one told as sure is wrong.</summary>
    private static Mark Same(bool isManOne, IReadOnlyList<LookAnswer.Person> people)
    {
        if (people.Count > 1) return people.Count(person => person.Sure) > 1 ? Mark.Wrong : Mark.Unsure;
        if (people is not [var one] || one.Like == LookAnswer.Likeness.CannotTell) return Mark.Unsure;

        return (one.Like == LookAnswer.Likeness.Man1) == isManOne ? Mark.Right : Mark.Wrong;
    }

    /// <summary>Wrong when the sure ones are over, or short by more than the unsure ones explain.</summary>
    private static Mark Count(int truth, IReadOnlyList<LookAnswer.Person> people)
    {
        var sure = people.Count(person => person.Sure);
        if (sure > truth || people.Count < truth) return Mark.Wrong;

        return sure == truth && people.Count == truth ? Mark.Right : Mark.Unsure;
    }

    /// <summary>What was found, left out and made up of the steps.</summary>
    private static CallMark Doing(IReadOnlyList<CaseStep> truth, IReadOnlyList<LookAnswer.Step> told)
    {
        var sure = told.Where(step => step.Sure).ToList();
        var found = FindInOrder(truth, sure);
        var missing = truth.Count(step => !step.Optional) - found.Count(step => !step.Optional);
        var madeUp = sure.Count(step => IsMadeUp(step, truth));
        var mark = madeUp > 0 ? Mark.Wrong : missing > 0 ? Mark.Unsure : Mark.Right;
        return new CallMark(mark, found.Count, missing, madeUp);
    }

    /// <summary>Whether no listed step holds its kind at its photo, one photo either way.</summary>
    private static bool IsMadeUp(LookAnswer.Step told, IReadOnlyList<CaseStep> truth) =>
        told.Kind is not (StepKind.StaysStill or StepKind.Turns or StepKind.Other) &&
        !truth.Any(step => step.Kinds.Contains(told.Kind) && told.Photo >= step.From - 1 &&
            told.Photo <= step.To + 1);

    /// <summary>
    /// The most true steps that were told within their photos and in the order they happened, the required ones before
    /// the optional.
    /// </summary>
    private static List<CaseStep> FindInOrder(IReadOnlyList<CaseStep> truth, List<LookAnswer.Step> told)
    {
        var best = new (int Weight, List<CaseStep> Steps)[truth.Count + 1, told.Count + 1];
        for (var at = 0; at <= truth.Count; at++)
        for (var next = 0; next <= told.Count; next++)
        {
            best[at, next] = (0, []);
            if (at == 0 || next == 0) continue;

            var (step, said) = (truth[at - 1], told[next - 1]);
            var found = best[at - 1, next].Weight >= best[at, next - 1].Weight
                ? best[at - 1, next]
                : best[at, next - 1];
            var fits = step.Kinds.Contains(said.Kind) && said.Photo >= step.From && said.Photo <= step.To;
            var (before, steps) = best[at - 1, next - 1];
            var with = before + (step.Optional ? 1 : Required);
            best[at, next] = fits && with > found.Weight ? (with, [.. steps, step]) : found;
        }

        return best[truth.Count, told.Count].Steps;
    }
}
