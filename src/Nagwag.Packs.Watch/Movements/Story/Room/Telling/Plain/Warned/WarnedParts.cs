using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.People.Postures;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain.Warned;

/// <summary>
/// Takes out of how somebody was, and out of one warning, what another warning says of them already, so the person
/// reads each thing once. What no warning says stays.
/// </summary>
internal static class WarnedParts
{
    /// <summary>What comes before a thing in the hands.</summary>
    private static readonly string[] BeforeAThing = ["with", "holding", "carrying"];

    /// <summary>What joins two things done, and means nothing once the second is left out.</summary>
    private static readonly string[] Joins = ["and", "while"];

    /// <summary>How somebody was in this step, without what the warnings of the same photo say.</summary>
    /// <param name="step">A step of theirs.</param>
    /// <param name="others">All that is told with it, or right after it.</param>
    public static Sighting LeaveOut(RoomStep step, IEnumerable<RoomStep> others) =>
        LeaveOut(step.How!, WarningsBeside(step, others));

    /// <summary>How somebody was, without what these warnings about them say.</summary>
    public static Sighting LeaveOut(Sighting seen, IEnumerable<RoomStep> warnings)
    {
        // A warning whose words didn't fit its sentence said nothing that could be left out here.
        List<Said> said =
            [.. warnings.Select(one => new Said(one.Kind, WarnedWords.TellDetail(one))).Where(one => one.Words != "")];
        if (said.Count == 0) return seen;

        var (does, holds) = (DoingWords.Mend(seen.Does), seen.Holds ?? "");
        var isADeed = IsSaid(does, StepKind.TriesToGetIn, said) || IsSaid(does, StepKind.Climbs, said);
        var (left, held) = (isADeed ? "" : LeaveOutThing(does, said), LeaveOutThings(holds, said));
        if (left == does && held == holds) return seen;

        // Whoever climbs a wall isn't told of as standing.
        var isPlain = seen.Posture is PersonPosture.Standing or PersonPosture.Walking or PersonPosture.Leaving;
        return seen with
        {
            Does = left,
            Holds = held,
            Posture = isADeed && isPlain ? PersonPosture.CannotTell : seen.Posture,
            IsPartTold = true
        };
    }

    /// <summary>What stands behind this warning, without what another one of the same photo says.</summary>
    /// <param name="step">The warning.</param>
    /// <param name="others">All that is told with it.</param>
    public static string TellDetail(RoomStep step, IEnumerable<RoomStep> others)
    {
        List<RoomStep> beside = [.. WarningsBeside(step, others).Where(one => one.Kind != step.Kind)];
        var own = WarnedWords.TellDetail(step);
        if (step.Kind is StepKind.HasAWeapon)
        {
            // The model named the weapon only in the deed, which has a warning of its own.
            return beside.Exists(one => WarnedWords.TellDetail(one) == own) &&
                   CutThing(own) is var (_, thing) && WarningWords.FindWeapons(thing).Count > 0
                ? SightingWords.AddArticle(thing)
                : own;
        }

        // Warnings are told in the order of their kinds, the weapon first.
        List<Said> said =
            [.. beside.Where(one => one.Kind < step.Kind).Select(one => new Said(one.Kind, TellDetail(one, [step])))];
        // The same words twice say nothing new, and the warning is whole without them.
        if (said.Exists(one => one.Words == own)) return "";

        // Cut short it still has to name the gate or the wall.
        var left = LeaveOutThing(own, said);
        return Find(step.Kind, left).Count > 0 ? left : own;
    }

    private static IEnumerable<RoomStep> WarningsBeside(RoomStep step, IEnumerable<RoomStep> others) =>
        others.Where(one => one.IsWarning && one.Of == step.Of && one.At == step.At);

    private static IReadOnlyList<string> Find(StepKind kind, string words) => kind switch
    {
        StepKind.HasAWeapon => WarningWords.FindWeapons(words),
        StepKind.TriesToGetIn => WarningWords.FindWaysTried(words),
        StepKind.Climbs => WarningWords.FindClimbed(words),
        _ => []
    };

    private static bool IsSaid(string words, StepKind kind, List<Said> said)
    {
        if (words.Length > 0 && said.Exists(one => one.Kind == kind && one.Words == words)) return true;

        // The same deed in other words may be done with a weapon that no warning named.
        var (named, weapons) = (Find(kind, words), WarningWords.FindWeapons(words));
        return named.Count > 0 && weapons.All(IsNamedWeapon) &&
               said.Exists(one => one.Kind == kind && named.All(Find(kind, one.Words).Contains));

        bool IsNamedWeapon(string name) => said.Exists(one =>
            one.Kind is StepKind.HasAWeapon && WarningWords.FindWeapons(one.Words).Contains(name));
    }

    /// <summary>Of "a knife and a bag" the bag stays, unless a warning names it too.</summary>
    private static string LeaveOutThings(string things, List<Said> said)
    {
        var each = things.Split([", ", " and "], StringSplitOptions.RemoveEmptyEntries);
        var kept = each.Where(thing => !IsSaidThing(thing)).ToList();
        return kept.Count == each.Length ? things : string.Join(" and ", kept);

        bool IsSaidThing(string thing) =>
            said.Exists(one => $" {one.Words} ".Contains($" {thing} ")) ||
            IsSaid(thing, StepKind.HasAWeapon, said);
    }

    /// <summary>"Walking along the road with a knife" is still walking along the road.</summary>
    private static string LeaveOutThing(string doing, List<Said> said)
    {
        if (said.Exists(one => one.Words == doing)) return "";

        return CutThing(doing) is var (before, thing) && LeaveOutThings(thing, said).Length == 0 ? before : doing;
    }

    /// <summary>What they do and the thing they do it with; none when no thing stands at the end.</summary>
    private static (string Before, string Thing)? CutThing(string doing)
    {
        var words = doing.Split(' ');
        var at = Array.FindLastIndex(words, BeforeAThing.Contains);
        if (at < 0) return null;

        var before = words[..at].Reverse().SkipWhile(Joins.Contains).Reverse();
        return (string.Join(' ', before), string.Join(' ', words[(at + 1)..]));
    }

    /// <summary>What a warning said behind its own sentence.</summary>
    private sealed record Said(StepKind Kind, string Words);
}
