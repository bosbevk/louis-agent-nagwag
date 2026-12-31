using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;

/// <summary>One thing that happened, as it was seen then.</summary>
/// <param name="At">When, in UTC.</param>
/// <param name="Who">Whom it is about; none when it is about nobody of the scene.</param>
/// <param name="Words">What it was.</param>
/// <param name="SaidBy">Who says so. Only the program's stands as a fact.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneHappening(DateTimeOffset At, SceneId? Who, string Words, SceneSource SaidBy)
{
    /// <summary>What it was, cut to so many letters. A model's words say that they only seem so.</summary>
    public string TellWords(int letters)
    {
        var words = SceneWords.TakeOrNotSeen(Words, letters);
        return SaidBy is SceneSource.Program ? words : SceneWords.Fill(SceneMessage.ItSeems, words);
    }
}
