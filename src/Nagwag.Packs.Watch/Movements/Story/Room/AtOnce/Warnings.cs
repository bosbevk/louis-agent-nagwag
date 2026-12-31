using System.Globalization;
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
    /// <summary>What of the list is new of this one, each once while they stay.</summary>
    /// <param name="member">Who they are, with how long they have been there.</param>
    /// <param name="now">How they are in this look alone.</param>
    /// <param name="at">When that was, in UTC.</param>
    /// <param name="list">What is warned of.</param>
    public static IReadOnlyList<(StepKind Kind, string Words)> Find(RoomMember member, Sighting now,
        DateTimeOffset at, AtOnceList list) =>
        member.Other is null ? [.. FindAll(member, now, at, list).Where(one => member.WarnOnce(one.Kind))] : [];

    private static IEnumerable<(StepKind Kind, string Words)> FindAll(RoomMember member, Sighting now,
        DateTimeOffset at, AtOnceList list)
    {
        string[] said = [now.Holds ?? "", now.Does];
        if (list.Weapon && Array.Find(said, WarningWords.NameAWeapon) is { } weapon)
            yield return (StepKind.HasAWeapon, weapon);
        if (list.GettingIn && WarningWords.SayTheyTry(now.Does)) yield return (StepKind.TriesToGetIn, now.Does);
        if (list.Climbing && WarningWords.SayTheyClimb(now.Does)) yield return (StepKind.Climbs, now.Does);
        if (list.CoveredFaceAtNight && now.Details.Face is FaceKind.CoveredFace && list.IsNight(at))
            yield return (StepKind.CoversTheirFace, "");
        if (list.StayingLong && at - member.HereSince > list.StaysLongAfter)
            yield return (StepKind.StaysLong, TellMinutes(list.StaysLongAfter));
    }

    private static string TellMinutes(TimeSpan time) =>
        string.Create(CultureInfo.InvariantCulture, $"{time.TotalMinutes:0.#} min");
}
