using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Plainer;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid.Parked;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Story.Others;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding;

/// <summary>What of an AI's words about one look tells the person something that the visit bears out.</summary>
internal sealed class BorneOutWords
{
    private Scene? _scene;
    private DoingReading? _action;
    private SceneNames _names = SceneNames.None;

    /// <summary>
    /// The AI is woken with this scene, with what the last photos said somebody did, and with what everybody is called.
    /// </summary>
    public void NoteWoken(Scene scene, DoingReading? action, SceneNames names) =>
        (_scene, _action, _names) = (scene, action, names);

    /// <summary>These words as the person may read them; empty when nothing of them is left.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="look">The look they are about.</param>
    /// <param name="answers">What the Looking agent answered to the AI's own questions; none without any.</param>
    public string Keep(string words, RoomLook look, IReadOnlyList<string>? answers = null)
    {
        var said = new WarningsSaid(look, _scene, _action, answers ?? []);
        var isWarned = look.Untold.Any(step => step.IsWarning);
        var known = LikeItself.TakeOut(UnknownSaid.TakeOut(ViewWords.Mend(words)));
        var warned = UnsaidWarnings.TakeOut(known, said, isWarned);
        // What these leave of a sentence is tidied by the one after it.
        var told = NothingDone.TakeOut(HandsUnseen.TakeOut(
            StandsThere.TakeOut(GoneAlready.TakeOut(warned, _scene, _names))));
        told = SelfSaid.TakeOut(StandingWords.TakeOut(told, new StandingProof(look, _scene, _action)));
        told = DrivenOn.TakeOut(ParkedThere.TakeOut(GoneCars.TakeOut(told, look), look), look);
        told = KnownSex.Write(told, look.Reading.Persons.Count);
        return LongestLine.Cut(NewSentences.TakeOutNothings(told, look));
    }

    /// <summary>Whether they speak of what the person is warned of at once, which is told however late it is.</summary>
    public static bool Warns(string words) =>
        WarningWords.FindWeapons(words).Count > 0 || WarningWords.FindWaysTried(words).Count > 0 ||
        WarningWords.FindClimbed(words).Count > 0;
}
