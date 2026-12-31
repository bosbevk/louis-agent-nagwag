using Nagwag.Bench.Checks.Scenes.Counting;
using Nagwag.Packs.Watch.Movements.Waking.Turns;

namespace Nagwag.Bench.Checks.Scenes.Kept;

/// <summary>What came of one question.</summary>
/// <param name="Ending">How the model ended its turn; none when it didn't call the tool as it should.</param>
/// <param name="Words">Its words for the person, or what it wrote beside the tool when it never called it.</param>
/// <param name="IsRightEnding">Whether the turn may end like that for this scene.</param>
/// <param name="Counts">What is wrong with the words.</param>
/// <param name="TokensIn">The tokens it was sent; none when the provider didn't say.</param>
/// <param name="TokensOut">The tokens it wrote, its thinking among them.</param>
/// <param name="Seconds">How long it took.</param>
/// <param name="Usd">What it cost, in US dollars.</param>
public sealed record TrialAnswer(Finding? Ending, string Words, bool IsRightEnding, AnswerCounts Counts, long? TokensIn,
    long? TokensOut, double Seconds, decimal Usd);
