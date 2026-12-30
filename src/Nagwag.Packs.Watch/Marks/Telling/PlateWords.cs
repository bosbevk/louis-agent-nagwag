using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Messages.Marks.Holes;

namespace Nagwag.Packs.Watch.Marks.Telling;

/// <summary>What stands under somebody's name on a photo, each part in words of ours.</summary>
/// <param name="Clothing">What they wear; empty when that isn't known.</param>
/// <param name="Posture">How they hold themselves; empty when that isn't known or isn't drawn.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PlateWords(string Clothing = "", string Posture = "")
{
    /// <summary>All of it, such as "blue shirt, sitting"; empty when nothing is known.</summary>
    public string TellAll()
    {
        if (Clothing.Length == 0) return Posture;
        if (Posture.Length == 0) return Clothing;

        var both = new ClothingAndPostureHoles(Clothing, Posture);
        return MessageText.Format(MarkMessage.ClothingAndPosture, both);
    }
}
