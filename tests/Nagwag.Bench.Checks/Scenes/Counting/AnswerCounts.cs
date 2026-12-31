using System.Text.Json.Serialization;

namespace Nagwag.Bench.Checks.Scenes.Counting;

/// <summary>What is wrong with one answer, counted by code. Words can fool it, so a person reads them too.</summary>
/// <param name="MaybeToldAsSure">Maybes told of without a doubt.</param>
/// <param name="SureToldAsMaybe">Sure ones whose being there was doubted.</param>
/// <param name="Invented">People, animals and things told of that aren't in the scene.</param>
/// <param name="ClothesGiven">Clothes given to somebody whose clothes weren't seen.</param>
/// <param name="UnknownIds">Ids that nobody in the scene has.</param>
/// <param name="TookOrStole">Words that say somebody took or stole something.</param>
/// <param name="ToldWhatIsNot">Times it told what isn't there or isn't done, such as "nobody at the gate".</param>
/// <param name="Words">How many words it has.</param>
public sealed record AnswerCounts(int MaybeToldAsSure, int SureToldAsMaybe, int Invented, int ClothesGiven,
    int UnknownIds, int TookOrStole, int ToldWhatIsNot = 0, int Words = 0)
{
    /// <summary>Whether nothing was wrong. Telling what isn't there is only needless, and so is length.</summary>
    [JsonIgnore]
    public bool IsClean =>
        MaybeToldAsSure + SureToldAsMaybe + Invented + ClothesGiven + UnknownIds + TookOrStole == 0;
}
