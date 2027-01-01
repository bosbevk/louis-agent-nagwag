using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;

/// <summary>Writes the scene after a look in every form, whichever the Manager agent gets, to look up later.</summary>
internal static class KeptScene
{
    /// <summary>The scene that is kept with the photo.</summary>
    /// <param name="photo">The photo of the look.</param>
    /// <param name="look">The look.</param>
    /// <param name="scene">The scene as it stands after it.</param>
    /// <param name="tellTime">Writes a time as the person reads times.</param>
    /// <param name="draw">Draws the person's own picture of it.</param>
    public static PhotoScene Write(EyePhoto photo, RoomLook look, Scene scene, Func<DateTimeOffset, string> tellTime,
        Func<Scene, string> draw)
    {
        var sheet = new SceneFit(tellTime, SceneLimits.Default).Fit(scene);
        return new PhotoScene(photo.CaptureSequence, look.At, look.IsMaybe, SceneJson.Write(sheet),
            SceneText.Write(sheet), SceneSvg.WriteForModel(sheet), draw(scene));
    }
}
