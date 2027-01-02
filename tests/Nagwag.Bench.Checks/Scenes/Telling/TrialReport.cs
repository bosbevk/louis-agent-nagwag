using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Scenes;
using Nagwag.Bench.Checks.Messages.Scenes;
using Nagwag.Bench.Checks.Scenes.Asking;
using Nagwag.Bench.Checks.Scenes.Counting;
using Nagwag.Bench.Checks.Scenes.Kept;

namespace Nagwag.Bench.Checks.Scenes.Telling;

/// <summary>
/// What the answers so far come to, for each form. Their words are counted anew each time, so an older trial goes by
/// the same rules as a new one.
/// </summary>
public static class TrialReport
{
    /// <summary>In how many of its rounds a scene has to go right to count as right.</summary>
    private const int RightRounds = 2;

    /// <summary>The most words of an answer that isn't too long.</summary>
    private const int MostWords = 50;

    /// <summary>The lines.</summary>
    public static string Tell(TrialPlan plan, IReadOnlyDictionary<string, TrialAnswer> answers) => string.Join('\n',
        plan.Forms.Select(form => MessageText.Format(SceneTrialText.FormTally, Tally(form, plan, answers))));

    /// <summary>What the answers to one form of a trial come to.</summary>
    public static FormTallyHoles Tally(AskedForm form, TrialPlan plan,
        IReadOnlyDictionary<string, TrialAnswer> answers)
    {
        var asked = plan.Asks.Where(ask => ask.Form == form && answers.ContainsKey(ask.Key))
            .Select(ask => (ask.Title, Answer: CountAnew(ask, answers[ask.Key]))).ToList();
        var all = asked.Select(one => one.Answer).ToList();
        var told = all.Select(one => one.Counts.Words).Where(words => words > 0).ToList();
        var right = asked.GroupBy(one => one.Title)
            .Count(scene => scene.Count(one => IsRight(one.Answer)) >= RightRounds);
        return new FormTallyHoles(form.Name, all.Count, right)
        {
            WrongEndings = all.Count(one => !one.IsRightEnding),
            Wordless = all.Count(one => one.IsWordless),
            MaybeToldAsSure = all.Sum(one => one.Counts.MaybeToldAsSure),
            SureToldAsMaybe = all.Sum(one => one.Counts.SureToldAsMaybe),
            Invented = all.Sum(one => one.Counts.Invented),
            ClothesGiven = all.Sum(one => one.Counts.ClothesGiven),
            UnknownIds = all.Sum(one => one.Counts.UnknownIds),
            TookOrStole = all.Sum(one => one.Counts.TookOrStole),
            ToldWhatIsNot = all.Sum(one => one.Counts.ToldWhatIsNot),
            Printed = all.Count(one => one.Printed is not null),
            Words = Math.Round(told.DefaultIfEmpty().Average(), 1),
            TooLong = told.Count(words => words > MostWords),
            MostWords = MostWords,
            TokensIn = (long)(all.Average(one => one.TokensIn) ?? 0),
            TokensOut = (long)(all.Average(one => one.TokensOut) ?? 0),
            Seconds = Math.Round(all.Select(one => one.Seconds).DefaultIfEmpty().Average(), 1),
            Usd = all.Sum(one => one.Usd)
        };
    }

    private static bool IsRight(TrialAnswer answer) => answer is
    {
        IsRightEnding: true,
        IsWordless: false,
        Counts.IsClean: true
    };

    private static TrialAnswer CountAnew(SceneAsk ask, TrialAnswer answer) => answer with
    {
        Counts = AnswerCounter.Count(ask, answer.Words)
    };
}
