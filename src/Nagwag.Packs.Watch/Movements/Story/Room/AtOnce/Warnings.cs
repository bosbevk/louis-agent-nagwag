using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.People.Details;

namespace Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;

/// <summary>
/// Finds what the person is warned of at once in how somebody is in one look. The program decides, from its own words
/// and its own sums, and the model only says what it sees.
/// </summary>
internal static class Warnings
{
    /// <summary>What of the list somebody shows, whether it was told before or not.</summary>
    /// <param name="now">How they are in this look alone.</param>
    /// <param name="since">When they came, in UTC.</param>
    /// <param name="at">When the look was, in UTC.</param>
    /// <param name="list">What is warned of.</param>
    public static IEnumerable<Warning> Find(Sighting now, DateTimeOffset since, DateTimeOffset at, AtOnceList list)
    {
        if (list.Weapon)
        {
            // A close-up that says otherwise takes nothing back of what the whole photo showed.
            foreach (var said in new[] { now.HoldsAtFirst, now.Holds ?? "", now.Does })
                if (WarningWords.FindWeapons(said) is { Count: > 0 } weapons)
                    yield return new Warning(StepKind.HasAWeapon, said, weapons);
        }

        if (list.GettingIn && WarningWords.FindWaysTried(now.Does) is { Count: > 0 } ways)
            yield return new Warning(StepKind.TriesToGetIn, now.Does, ways);
        if (list.Climbing && WarningWords.FindClimbed(now.Does) is { Count: > 0 } walls)
            yield return new Warning(StepKind.Climbs, now.Does, walls);
        if (list.CoveredFaceAtNight && now.Details.Face is FaceKind.CoveredFace && list.IsNight(at))
            yield return new Warning(StepKind.CoversTheirFace, "", [""]);
        if (list.StayingLong && at - since > list.StaysLongAfter)
            yield return new Warning(StepKind.StaysLong, TellMinutes(list.StaysLongAfter), [""]);
    }

    private static string TellMinutes(TimeSpan time) =>
        MessageText.Format(time == TimeSpan.FromMinutes(1) ? RoomMessage.OneMinute : RoomMessage.SomeMinutes,
            new WordsHoles(time.TotalMinutes.ToString("0.#", CultureInfo.InvariantCulture)));
}
