using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Reading;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;

/// <summary>How the Manager agent gets the scene of a visit: in which forms, on which drawing of the place.</summary>
/// <param name="Forms">The forms, in the order they stand in.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SceneSetup(IReadOnlyList<SceneForm> Forms)
{
    /// <summary>JSON alone, with no drawing of the place.</summary>
    public static SceneSetup Default { get; } = new([SceneForm.Json]);

    /// <summary>The drawing of the place; blank when there is none, and then every place is "not known".</summary>
    internal SceneBackground Background { get; init; } = SceneBackground.Blank;

    /// <summary>
    /// The same on the drawing in this file; none when it isn't there, is too large or isn't a plain drawing.
    /// </summary>
    public SceneSetup? OnTheDrawingIn(string file) =>
        BackgroundFile.Read(file).Background is { } background ? this with { Background = background } : null;

    /// <summary>The scene in these forms. It holds words of a model, so it goes to an AI only in a frame.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="tellTime">Writes a time as the person reads times.</param>
    internal string Write(Scene scene, Func<DateTimeOffset, string> tellTime) =>
        SceneForms.Write(new SceneFit(tellTime, SceneLimits.Default).Fit(scene), Forms);
}
