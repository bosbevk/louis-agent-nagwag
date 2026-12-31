using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;

/// <summary>
/// A scene as the Manager agent gets it: the text, and the drawing under it. Both hold words of a model, so whoever
/// sends it on puts it in a frame.
/// </summary>
internal static class ScenePair
{
    /// <summary>The two, a blank line between them.</summary>
    public static string Write(SceneSheet sheet) => $"{SceneText.Write(sheet)}\n\n{SceneSvg.Write(sheet)}";
}
