using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries.Words;

/// <summary>What an animal or a thing was called and its colour, as fields.</summary>
internal static class NameWords
{
    /// <summary>The name, which is always somebody's guess and says whose when only RF-DETR made it.</summary>
    public static SceneField Tell(string name, SceneSource by, int letters)
    {
        var said = SceneWords.TakeOrNotSeen(name, letters);
        if (by is SceneSource.RfDetr) said = MessageText.Format(SceneMessage.OnlyRfDetr, new SceneWordsHoles(said));
        return new SceneField(SceneFieldName.LooksLike, said, by);
    }

    /// <summary>The colour by the Looking agent's word for it.</summary>
    public static SceneField TellColour(ClothingColour colour)
    {
        var said = colour is ClothingColour.CannotTell ? MessageText.Format(SceneMessage.NotSeen) : colour.Wire();
        return new SceneField(SceneFieldName.Colour, said, SceneSource.LookingAgent);
    }
}
