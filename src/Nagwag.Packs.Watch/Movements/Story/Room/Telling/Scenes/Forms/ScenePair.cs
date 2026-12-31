using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;

/// <summary>
/// The two forms of a scene that go to an agent together. Both hold words of a model, so whoever sends them on puts
/// them in a frame.
/// </summary>
/// <param name="First">The form that stands first.</param>
/// <param name="Second">The form under it.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record ScenePair(SceneForm First, SceneForm Second)
{
    /// <summary>The pair the Manager agent gets.</summary>
    public static ScenePair OfTheManager { get; } = new(SceneForm.Json, SceneForm.Svg);

    /// <summary>The scene in both.</summary>
    public string Write(SceneSheet sheet) => Write(sheet, [First, Second]);

    /// <summary>The scene in each of these forms, in their order, with a blank line between them.</summary>
    public static string Write(SceneSheet sheet, IReadOnlyList<SceneForm> forms) =>
        string.Join("\n\n", forms.Select(form => form switch
        {
            SceneForm.Json => SceneJson.Write(sheet),
            SceneForm.Svg => SceneSvg.Write(sheet),
            _ => SceneText.Write(sheet)
        }));
}
