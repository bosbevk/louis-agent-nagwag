using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;

/// <summary>A scene as plain text. It holds words of a model, so whoever sends it on puts it in a frame.</summary>
internal static class SceneText
{
    /// <summary>The text.</summary>
    public static string Write(SceneSheet sheet)
    {
        List<string> lines = [sheet.Place.Length > 0 ? $"{sheet.Place}. {sheet.Head}" : sheet.Head];

        AddPart(SceneMessage.People, sheet.People.Select(one => one.Tell()), sheet.WhenEmpty.People);
        if (sheet.Animals.Count > 0) AddPart(SceneMessage.Animals, sheet.Animals.Select(one => one.Tell()), "");
        if (sheet.AlsoThere.Length > 0) lines.Add(SceneWords.Fill(SceneMessage.AlsoThere, sheet.AlsoThere));
        AddPart(SceneMessage.Things, sheet.Things.Select(one => one.Tell()), sheet.WhenEmpty.Things);
        AddPart(SceneMessage.Happened, sheet.Happened.Select(one => one.Tell()), sheet.WhenEmpty.Happened);
        AddPart(SceneMessage.Moved, sheet.Moved.SelectMany(one => one.Lines), sheet.WhenEmpty.Moved);
        if (sheet.NotTold.Length > 0) lines.Add(SceneWords.Fill(SceneMessage.NotTold, sheet.NotTold));
        lines.Add(SceneWords.Fill(SceneMessage.New, sheet.News));
        lines.Add(SceneWords.Fill(SceneMessage.Unknown, sheet.NotKnown));
        return string.Join('\n', lines);

        void AddPart(SceneMessage name, IEnumerable<string> part, string whenEmpty)
        {
            lines.Add(MessageText.Format(name));
            lines.AddRange(part.DefaultIfEmpty(whenEmpty));
        }
    }
}
