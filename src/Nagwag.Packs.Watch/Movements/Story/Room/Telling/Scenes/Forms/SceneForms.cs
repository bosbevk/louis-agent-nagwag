using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;

/// <summary>
/// Writes a scene in the forms an agent gets. Each holds words of a model, so whoever sends them on puts them in a
/// frame.
/// </summary>
internal static class SceneForms
{
    /// <summary>The scene in each of these forms, in their order, with a blank line between them.</summary>
    public static string Write(SceneSheet sheet, IReadOnlyList<SceneForm> forms) =>
        string.Join("\n\n", forms.Select(form => form switch
        {
            SceneForm.Json => SceneJson.Write(sheet),
            SceneForm.Svg => SceneSvg.WriteForModel(sheet),
            _ => SceneText.Write(sheet)
        }));
}
