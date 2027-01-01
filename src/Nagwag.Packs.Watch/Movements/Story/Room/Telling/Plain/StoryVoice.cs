using System.Globalization;
using Nagwag.Packs.Watch.Messages.Plain;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain.Warned;
using Nagwag.Packs.Watch.Reading.People.Postures;
using static Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain.SightingWords;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;

/// <summary>
/// Tells the steps of one visit as a story, and remembers whom the person heard of, so that "they" is always clear.
/// The room that holds it lets only one thread in.
/// </summary>
/// <param name="members">Everybody and everything of the visit.</param>
internal sealed class StoryVoice(IReadOnlyList<RoomMember> members)
{
    /// <summary>The people the person knows to be there.</summary>
    private readonly HashSet<RoomMember> _around = [];

    /// <summary>Everybody they were ever told of.</summary>
    private readonly HashSet<RoomMember> _known = [];

    /// <summary>Who was said to be still there, and how; empty when that is to be said again.</summary>
    private readonly List<(RoomMember Who, PersonPosture How)> _stillThere = [];

    /// <summary>These steps in whole sentences, in their order. Whoever did the same at once shares one.</summary>
    /// <param name="steps">What to tell.</param>
    /// <param name="untold">All that the person wasn't told of yet, these too. Its warnings are always told.</param>
    public string Tell(IReadOnlyList<RoomStep> steps, IReadOnlyList<RoomStep> untold)
    {
        List<string> said = [];
        // Who may have been somebody else has gone just the same.
        foreach (var alike in steps.GroupBy(step => (step.At, Kind: FindKind(step, steps),
                     IsUnsure: step.IsUnsure && step.Kind is not StepKind.LostSight, step.IsOfAPerson)))
        {
            // One without a number who turned out to be somebody of before isn't there twice.
            _around.RemoveWhere(one => !members.Contains(one) || HasGoneUntold(one, untold));
            _known.RemoveWhere(one => !members.Contains(one));
            var (kind, isOfAPerson) = (alike.Key.Kind, alike.Key.IsOfAPerson);
            said.AddRange(isOfAPerson ? TellPeople(kind, [.. alike], untold) : alike.Select(OtherWords.Tell));
            if (kind is StepKind.Crowd) KeepEverybody();
            if (!isOfAPerson) continue;

            foreach (var warned in alike.Where(step => step.IsWarning)) warned.Of!.WarnedOf.Add(warned);

            _stillThere.Clear();
            var isThere = kind is not (StepKind.Left or StepKind.LostSight);
            foreach (var who in alike.Select(step => step.Of!)) Keep(who, isThere);
        }

        return string.Join(' ', said);
    }

    /// <summary>The person read of these steps in other words.</summary>
    public void Note(IEnumerable<RoomStep> steps)
    {
        if (steps.Any(step => step.Kind is StepKind.Crowd)) KeepEverybody();
        foreach (var who in steps.Where(step => step.IsOfAPerson).Select(step => step.Of!))
            Keep(who, who.Presence is Presence.Here);
    }

    /// <summary>
    /// That whoever was told of is still there, once until somebody comes or goes or holds themselves otherwise; empty
    /// when there is nothing to say, or while the last look missed one of them.
    /// </summary>
    public string TakeStillThere()
    {
        List<RoomMember> here = [.. members.Where(one => one.IsSomebodyHere && _around.Contains(one))];
        List<(RoomMember, PersonPosture)> now = [.. here.Select(one => (one, one.Last.Posture))];
        if (here.Count == 0 || here.Exists(one => one.Missed > 0) || now.SequenceEqual(_stillThere)) return "";

        _stillThere.Clear();
        _stillThere.AddRange(now);
        List<Sighting> seen = [.. here.Select(one => WarnedParts.LeaveOut(one.Last, one.WarnedOf))];
        if (here is [var only]) return Say(SubjectOf(only, _around), SightingWords.Tell(seen[0]));

        var several = Fill(PlainMessage.SeveralAre, SeveralWords.Count(here.Count));
        return SeveralWords.TellAlike(seen) is { } alike
            ? Say(several, alike)
            : $"{Say(several, Text(PlainMessage.There))} {SeveralWords.TellEach(seen)}";

        static string Say(string who, string state) =>
            SeveralWords.Begin(Fill(PlainMessage.StillThere, who, OtherWords.TellAfter(state)));
    }

    /// <summary>The person knows of a crowd, and so of everybody in it.</summary>
    private void KeepEverybody()
    {
        foreach (var who in members.Where(one => one.IsSomebodyHere)) Keep(who, isThere: true);
    }

    /// <summary>Whether they went out of a crowd, of which the person isn't told.</summary>
    private static bool HasGoneUntold(RoomMember who, IReadOnlyList<RoomStep> untold) => !who.IsSomebodyHere &&
        !untold.Any(step => step.Of == who && step.Kind is StepKind.Left or StepKind.LostSight);

    private void Keep(RoomMember who, bool isThere)
    {
        _known.Add(who);
        if (isThere) _around.Add(who);
        else _around.Remove(who);
    }

    /// <summary>
    /// The kind this step is told as. When the last of them go at once and nobody saw how one of them went, that is
    /// said of them all.
    /// </summary>
    private StepKind FindKind(RoomStep step, IReadOnlyList<RoomStep> steps)
    {
        if (step is not { Kind: StepKind.Left, IsOfAPerson: true }) return step.Kind;

        List<RoomStep> gone =
        [
            .. steps.Where(one => one.At == step.At &&
                                  one is { IsOfAPerson: true, Kind: StepKind.Left or StepKind.LostSight })
        ];
        var isLast = !_around.Except(gone.Select(one => one.Of!)).Any();
        return isLast && gone.Exists(one => one.Kind is StepKind.LostSight) ? StepKind.LostSight : step.Kind;
    }

    private IEnumerable<string> TellPeople(StepKind kind, IReadOnlyList<RoomStep> steps,
        IReadOnlyList<RoomStep> untold) => kind switch
        {
            StepKind.Came => [TellCame(steps, untold)],
            StepKind.LostSight => TellGone([.. steps.Select(step => step.Of!)]),
            StepKind.NotPlaced => [Text(PlainMessage.NotPlaced)],
            StepKind.TurnedOutNew => [Text(PlainMessage.New)],
            _ => steps.Select(step => TellOne(step, untold))
        };

    private string TellCame(IReadOnlyList<RoomStep> steps, IReadOnlyList<RoomStep> untold)
    {
        List<Sighting> seen = [.. steps.Select(step => WarnedParts.LeaveOut(step, untold))];
        var hasOthers = _around.Count > 0;
        var says = steps[0].IsUnsure ? PlainMessage.NowIThink : PlainMessage.Now;
        if (seen is [var one])
        {
            var who = hasOthers
                ? TellDressed(one, PlainMessage.SomebodyElse, PlainMessage.SomebodyElseIn)
                : TellDressed(one, PlainMessage.Somebody, PlainMessage.SomebodyIn);
            return SeveralWords.Begin(Fill(says, Fill(PlainMessage.OneIs, who), SightingWords.Tell(one)));
        }

        var several = Fill(hasOthers ? PlainMessage.MoreAre : PlainMessage.SeveralAre, SeveralWords.Count(seen.Count));
        return SeveralWords.TellAlike(seen) is { } alike
            ? SeveralWords.Begin(Fill(says, several, alike))
            : $"{SeveralWords.Begin(Fill(says, several, Text(PlainMessage.There)))} {SeveralWords.TellEach(seen)}";
    }

    /// <summary>Whoever came, with their clothes as far as those were seen: "somebody in a red jacket".</summary>
    private static string TellDressed(Sighting seen, PlainMessage who, PlainMessage dressed)
    {
        var worn = seen.Looks?.TellClothing() ?? "";
        if (worn.Length == 0) return Text(who);

        // "In black" has its "in" already.
        return Fill(dressed, worn.StartsWith("in ", StringComparison.Ordinal) ? worn[3..] : AddArticle(worn));
    }

    private IEnumerable<string> TellGone(IReadOnlyList<RoomMember> gone)
    {
        var others = _around.Except(gone).Any();
        var together = (gone.Count, others) switch
        {
            (1, false) => PlainMessage.TheyAre,
            (2, false) => PlainMessage.BothAre,
            _ => PlainMessage.AllAre
        };
        // Which way they went was told right before, by the boxes.
        var wereSeen = gone.All(one => one.WayOff.Length > 0);
        if (!others)
            return [SeveralWords.Begin(Fill(wereSeen ? PlainMessage.IsGone : PlainMessage.Gone, Text(together)))];

        var says = gone.Count == 1 && !wereSeen ? PlainMessage.Gone : PlainMessage.IsGone;
        HashSet<RoomMember> among = [.. _around, .. gone];
        return gone.Select(one => SeveralWords.Begin(Fill(says, Fill(PlainMessage.OneIs, Call(one, among)))));
    }

    /// <summary>What happened with one person who was told of before.</summary>
    private string TellOne(RoomStep step, IReadOnlyList<RoomStep> untold)
    {
        var who = step.Of!;
        return SeveralWords.Begin(step.Kind switch
        {
            StepKind.CameBack => Fill(step.IsUnsure ? PlainMessage.BackIThink : PlainMessage.Back,
                SubjectOf(who, _known),
                OtherWords.TellAfter(SightingWords.Tell(WarnedParts.LeaveOut(step, untold)))),
            StepKind.Left when IsAlone(who, _around) => Fill(PlainMessage.Left, Text(PlainMessage.TheyHave)),
            StepKind.Left => Fill(PlainMessage.Left, Fill(PlainMessage.OneHas, Call(who, _around))),
            // They go by their place here, since their clothes are what is in doubt.
            StepKind.Unsure when step.Words.Length > 0 =>
                Fill(PlainMessage.Wearing, SubjectOf(who, _around, byClothes: false), step.Words),
            StepKind.Unsure => Fill(PlainMessage.CannotTellIfStill,
                IsAlone(who, _around) ? Text(PlainMessage.Them) : Call(who, _around, byClothes: false)),
            // That they look like the one in the middle would say nothing: that is where they are themselves.
            StepKind.TurnedOutKnown => !IsAlone(who, _known) && CallByClothes(who, _known) is { } dressed
                ? Fill(PlainMessage.LikeOne, dressed)
                : Text(PlainMessage.LikeBefore),
            StepKind.Went => Fill(PlainMessage.Now,
                IsAlone(who, _around) ? Text(PlainMessage.They) : Call(who, _around), step.Words),
            _ when step.IsWarning => WarnedWords.Tell(step, IsAlone(who, _around) ? null : Call(who, _around),
                WarnedParts.TellDetail(step, untold)),
            _ => StepWords.Tell([step])
        });
    }

    private static bool IsAlone(RoomMember who, IEnumerable<RoomMember> among) => among.All(one => one == who);

    /// <summary>"They are", or "the one in the black jacket is" where they have to be told apart.</summary>
    private static string SubjectOf(RoomMember who, IReadOnlySet<RoomMember> among, bool byClothes = true) =>
        IsAlone(who, among)
            ? Text(PlainMessage.TheyAre)
            : Fill(PlainMessage.OneIs, Call(who, among, byClothes));

    /// <summary>
    /// What tells this one from the others: their clothes, else their place, and a number only when neither does.
    /// </summary>
    private static string Call(RoomMember who, IEnumerable<RoomMember> among, bool byClothes = true)
    {
        List<RoomMember> others = [.. among.Where(one => one != who)];
        if (byClothes && CallByClothes(who, others) is { } dressed) return dressed;

        var place = StateWords.TellSpot(who.Last.Spot);
        if (place.Length > 0 && !others.Exists(one => one.Last.Spot == who.Last.Spot))
            return Fill(PlainMessage.TheOne, place);

        return who.Number is { } number
            ? Fill(PlainMessage.Numbered, number.ToString(CultureInfo.InvariantCulture))
            : Text(PlainMessage.TheUnplaced);
    }

    /// <summary>"The one in the black jacket"; none when they wear nothing that tells them from these others.</summary>
    private static string? CallByClothes(RoomMember who, IEnumerable<RoomMember> among)
    {
        var worn = ClothesOf(who);
        if (worn.Length == 0 || among.Any(one => one != who && ClothesOf(one) == worn)) return null;

        // "In black" says so by itself already.
        var clothes = worn.StartsWith("in ", StringComparison.Ordinal) ? worn : Fill(PlainMessage.InThe, worn);
        return Fill(PlainMessage.TheOne, clothes);

        static string ClothesOf(RoomMember one) => one.Last.Looks?.TellClothing() ?? "";
    }
}
