using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;
using Nagwag.Packs.Watch.Reading.Doing;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding;

/// <summary>What of an AI's words about one look tells the person something that the visit bears out.</summary>
internal sealed class BorneOutWords
{
    private Scene? _scene;
    private DoingReading? _action;

    /// <summary>The AI is woken with this scene, and with what the last photos said somebody did.</summary>
    public void NoteWoken(Scene scene, DoingReading? action) => (_scene, _action) = (scene, action);

    /// <summary>These words as the person may read them; empty when nothing of them is left.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="look">The look they are about.</param>
    /// <param name="answers">What the Looking agent answered to the AI's own questions; none without any.</param>
    public string Keep(string words, RoomLook look, IReadOnlyList<string>? answers = null)
    {
        var said = new WarningsSaid(look, _scene, _action, answers ?? []);
        var isWarned = look.Untold.Any(step => step.IsWarning);
        var told = NothingDone.TakeOut(UnsaidWarnings.TakeOut(ViewWords.Mend(words), said, isWarned));
        var proof = new StandingProof(look, _scene, _action);
        return NewSentences.TakeOutNothings(StandingWords.TakeOut(told, proof), look);
    }

    /// <summary>Whether they speak of what the person is warned of at once, which is told however late it is.</summary>
    public static bool Warns(string words) =>
        WarningWords.FindWeapons(words).Count > 0 || WarningWords.FindWaysTried(words).Count > 0 ||
        WarningWords.FindClimbed(words).Count > 0;
}
