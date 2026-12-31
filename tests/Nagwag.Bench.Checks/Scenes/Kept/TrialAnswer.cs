using System.Text.Json.Serialization;
using Nagwag.Bench.Checks.Scenes.Counting;
using Nagwag.Packs.Watch.Movements.Waking.Turns;

namespace Nagwag.Bench.Checks.Scenes.Kept;

/// <summary>What came of one question.</summary>
/// <param name="Ending">How the model ended its turn; none when it named no ending.</param>
/// <param name="Words">Its words for the person, read from its text when they weren't in a call of the tool.</param>
/// <param name="IsRightEnding">Whether the turn may end like that for this scene.</param>
/// <param name="Counts">What is wrong with the words.</param>
/// <param name="TokensIn">The tokens it was sent; none when the provider didn't say.</param>
/// <param name="TokensOut">The tokens it wrote, its thinking among them.</param>
/// <param name="Seconds">How long it took.</param>
/// <param name="Usd">What it cost, in US dollars.</param>
/// <param name="Printed">The whole text its words came in; none when they came in a call of the tool.</param>
public sealed record TrialAnswer(Finding? Ending, string Words, bool IsRightEnding, AnswerCounts Counts, long? TokensIn,
    long? TokensOut, double Seconds, decimal Usd, string? Printed = null)
{
    /// <summary>Whether it had something to tell and then told nothing.</summary>
    [JsonIgnore]
    public bool IsWordless => Ending is not (null or Finding.NothingNew) && Words.Length == 0;
}
