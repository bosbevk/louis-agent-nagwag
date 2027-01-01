using Nagwag.Packs.Watch.Messages.Plain;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using static Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain.SightingWords;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain.Warned;

/// <summary>
/// What the person is warned of, in the chat's own sentences. A model's words stand behind one only where they fit.
/// </summary>
internal static class WarnedWords
{
    /// <summary>The warning as a whole sentence.</summary>
    /// <param name="step">What is warned of.</param>
    /// <param name="who">Who it is, such as "the one on the left"; none where "they" is clear.</param>
    public static string Tell(RoomStep step, string? who)
    {
        var has = who is null ? Text(PlainMessage.TheyHave) : Fill(PlainMessage.OneHas, who);
        var seems = who is null ? Text(PlainMessage.TheySeem) : Fill(PlainMessage.OneSeems, who);
        return SeveralWords.EndWhole(step.Kind switch
        {
            StepKind.HasAWeapon => AddDetail(Fill(PlainMessage.LooksArmed, has), TellWeapon(step)),
            StepKind.TriesToGetIn => AddDetail(Fill(PlainMessage.TriesAWayIn, seems), DoingWords.Mend(step.Words)),
            StepKind.Climbs => AddDetail(Fill(PlainMessage.ClimbsAWall, seems), DoingWords.Mend(step.Words)),
            StepKind.CoversTheirFace => Fill(PlainMessage.FaceIsCovered,
                who is null ? Text(PlainMessage.TheirFace) : Fill(PlainMessage.FaceOf, who)),
            _ => Fill(PlainMessage.StaysLong, has, step.Words)
        });
    }

    /// <summary>The thing in their hands, or what they do with it when it was known by that.</summary>
    private static string TellWeapon(RoomStep step) => step.Words.Length > 0 && step.Words != step.How?.Does
        ? AddArticle(step.Words)
        : DoingWords.Mend(step.Words);

    private static string AddDetail(string warning, string detail) =>
        detail.Length == 0 ? warning : Fill(PlainMessage.Detail, warning, detail);
}
