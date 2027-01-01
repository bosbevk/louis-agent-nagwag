using LouisAgent.Choices;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding.Pictures;

/// <summary>
/// The vehicles the model called parked on a kept photo. It says so of a car that is driving in too, so the answer
/// about a photo leaves it out.
/// </summary>
internal static class ParkedCars
{
    private const string Parked = "parked";

    /// <summary>The words that go with it, as in "is parked".</summary>
    private static readonly string[] Before = ["is", "stands", "standing"];

    /// <summary>What was read of one person or thing, without that it is parked when it is a vehicle.</summary>
    public static string TakeOut(string piece)
    {
        List<string> words = [.. piece.Split(' ')];
        // The kind stands first, or second behind the finder's own word for it.
        if (!words.Take(2).Contains(OtherKind.Vehicle.Wire())) return piece;

        var at = words.FindIndex(word => word.StartsWith(Parked, StringComparison.OrdinalIgnoreCase));
        if (at < 0) return piece;

        words.RemoveAt(at);
        if (Before.Contains(words[at - 1].ToLowerInvariant())) words.RemoveAt(at - 1);
        return string.Join(' ', words);
    }
}
