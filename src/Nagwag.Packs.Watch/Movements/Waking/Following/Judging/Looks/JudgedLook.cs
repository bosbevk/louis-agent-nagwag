using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks;

/// <summary>Cuts the description of a photo that somebody asked for down to the people the verdict holds.</summary>
internal static class JudgedLook
{
    /// <summary>What a description says of people, for when the short question got no answer.</summary>
    public static ModelOpinion OpinionOf(LookReading look) => look.MostPeople switch
    {
        PeopleSeen.None => new ModelOpinion(ModelSaid.Nobody, 0, SecondOpinion.None),
        PeopleSeen.One => new ModelOpinion(ModelSaid.Person, 1, SecondOpinion.None),
        PeopleSeen.MoreThanOne =>
            new ModelOpinion(ModelSaid.Person, Math.Max(2, look.Persons.Count), SecondOpinion.None),
        _ => ModelOpinion.NoAnswer
    };

    /// <summary>The description as far as this verdict bears it out. All that isn't somebody stays.</summary>
    public static LookReading Cut(LookReading look, Judgement judged)
    {
        var sure = judged.Look.Sure;
        if (judged.Verdict.Verdict is not PersonVerdict.Person || sure == 0)
        {
            var people = judged.Verdict.Verdict is PersonVerdict.Nobody ? PeopleSeen.None : PeopleSeen.CannotTell;
            return LeaveOutPeople(look, people);
        }

        // Whoever stands where the finder has somebody comes first, and then the first of the list.
        List<int> kept =
        [
            .. Enumerable.Range(0, look.Persons.Count)
                .OrderByDescending(index => look.Marks?.Marks.FirstOrDefault(mark => mark.PersonAt == index) is
                    { } mark && judged.Look.Found.Any(found => Overlap.AreAlike(mark.Area, found.Area)))
                .Take(sure).Order()
        ];
        return look with
        {
            Reading = look.Reading with { People = sure == 1 ? PeopleSeen.One : PeopleSeen.MoreThanOne },
            Persons = [.. kept.Select(index => look.Persons[index])],
            Marks = JudgedReading.KeepMarks(look.Marks, kept)
        };
    }

    private static LookReading LeaveOutPeople(LookReading look, PeopleSeen people) => look with
    {
        Reading = look.Reading with
        {
            People = people,
            Seen = [.. look.Reading.Seen.Where(line => !MarkKinds.MayMeanAPerson(line.What))],
            CannotTell = [.. look.Reading.CannotTell.Where(line => !MarkKinds.MayMeanAPerson(line))]
        },
        Persons = [],
        Marks = JudgedReading.LeaveOutPeople(look.Marks)
    };
}
