using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Story.Going;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.News;

/// <summary>
/// What of a model's answer about a packet may be told of the one person in it. That somebody walks or stands still is
/// left out, since a model sees no movement in a few photos and then says that there is none.
/// </summary>
internal static class PacketWords
{
    /// <summary>What a model doesn't see reliably, or that says nothing by itself.</summary>
    private static readonly DoingKind[] NotTold =
        [DoingKind.WalksIn, DoingKind.WalksOut, DoingKind.Turns, DoingKind.StaysStill, DoingKind.Other];

    /// <summary>The same in the words of what goes on now.</summary>
    private static readonly string[] AboutMoving =
    [
        "approaching", "arriving", "coming", "crossing", "entering", "facing", "going", "leaving", "moving", "passing",
        "remaining", "running", "standing", "staying", "stepping", "stopping", "turning", "waiting", "walking"
    ];

    private static readonly string[] Articles = ["a", "an", "the"];

    private static readonly string[] Somebody = ["adult", "child", "man", "person", "somebody", "they", "woman"];

    /// <summary>What stands between two things that somebody does.</summary>
    private static readonly string[] Between = [" and ", " while ", " then ", ", ", "; ", ". "];

    /// <summary>
    /// The answer without all it says of walking and standing still, for whoever writes of it; none when that leaves
    /// nothing. What may be a warning stays as it was put.
    /// </summary>
    public static DoingReading? LeaveOutMoving(DoingReading? answer)
    {
        if (answer is null) return null;

        var left = answer with
        {
            Now = KeepDone(answer.Now),
            Steps = [.. answer.Steps.Where(step => step.Kind is DoingKind.Other || !NotTold.Contains(step.Kind))]
        };
        return left is { Now: "", Steps.Count: 0 } ? null : left;
    }

    /// <summary>What they do, as a look at one photo has it; empty when there is nothing to go by.</summary>
    public static string TellDoes(DoingReading? answer)
    {
        if (answer is null) return "";

        var now = WithoutWho(KeepDone(answer.Now)).TrimEnd('.');
        // What may be a warning is never left out for how it is put.
        if (BorneOutWords.Warns(now)) return now;

        var step = answer.Steps.LastOrDefault(one => one.Who is not DoingWho.Animal && !NotTold.Contains(one.Kind));
        if (step is not null) return $"{step.Kind.Wire().Replace('_', ' ')} {step.What}".Trim();

        return DoingWords.Mend(now).Length > 0 ? now : "";
    }

    /// <summary>Each thing done, but for walking and standing still and all that goes with those.</summary>
    private static string KeepDone(string now)
    {
        var parts = now.Split(Between, StringSplitOptions.RemoveEmptyEntries);
        var isLeftOut = false;
        List<string> kept = [];
        foreach (var part in parts)
        {
            // A part with no verb of its own, as "a bag" of "a box and a bag", goes with the one before it.
            if (VerbOf(part) is { Length: > 0 } verb) isLeftOut = AboutMoving.Contains(verb);
            if (!isLeftOut || BorneOutWords.Warns(part)) kept.Add(part);
        }

        return WayWords.LeaveOut(kept.Count == parts.Length ? now : string.Join(" and ", kept));
    }

    /// <summary>What is done in this part, as "walking"; empty when no known verb begins it.</summary>
    private static string VerbOf(string part)
    {
        var words = WithoutWho(part).Split(' ').SkipWhile(word => word is "is" or "are");
        return DoingWords.Mend(words.FirstOrDefault() ?? "");
    }

    /// <summary>"The person opens the gate" as "opens the gate", which is how a look has it.</summary>
    private static string WithoutWho(string now)
    {
        var words = now.Trim().TrimEnd('.').Split(' ', StringSplitOptions.RemoveEmptyEntries).AsSpan();
        if (words.Length > 0 && IsOneOf(Articles, words[0])) words = words[1..];
        return words.Length > 0 && IsOneOf(Somebody, words[0]) ? string.Join(' ', words[1..]) : now.Trim();
    }

    private static bool IsOneOf(string[] list, string word) => list.Contains(word, StringComparer.OrdinalIgnoreCase);
}
