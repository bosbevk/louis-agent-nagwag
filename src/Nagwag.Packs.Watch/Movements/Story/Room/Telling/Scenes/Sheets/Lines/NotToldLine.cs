using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets.Lines;

/// <summary>How much of the scene there was no room for, on one line.</summary>
internal static class NotToldLine
{
    /// <summary>The count of each kind; empty when all is told.</summary>
    /// <param name="told">What there is room for. Whoever is told of by id alone is told of.</param>
    /// <param name="whole">All of it.</param>
    /// <param name="sentences">How many sentences on how they moved are left out.</param>
    public static string Tell(Scene told, Scene whole, int sentences)
    {
        var kept = told.People.Concat<Entries.ISceneEntry>(told.Animals).Concat(told.LeftOut)
            .Select(one => one.Id).ToHashSet();
        (SceneMessage Message, int Count)[] counts =
        [
            (SceneMessage.OfThePeople, whole.People.Count(one => !kept.Contains(one.Id))),
            (SceneMessage.OfTheAnimals, whole.Animals.Count(one => !kept.Contains(one.Id))),
            (SceneMessage.OfTheThings, whole.Things.Count - told.Things.Count),
            (SceneMessage.OfTheHappenings, whole.Happened.Count - told.Happened.Count),
            (SceneMessage.OfTheMoves, sentences)
        ];
        return string.Join(", ", counts.Where(one => one.Count > 0)
            .Select(one => MessageText.Format(one.Message, new SceneCountHoles(one.Count))));
    }
}
