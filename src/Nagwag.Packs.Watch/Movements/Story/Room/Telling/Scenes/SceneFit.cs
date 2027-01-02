using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;

/// <summary>
/// Puts a scene in words and makes it fit, before any form is written. So all three forms hold the same, and each says
/// how much is left out.
/// </summary>
/// <param name="tellTime">Writes a time as the person reads times.</param>
/// <param name="limits">How much is told.</param>
internal sealed class SceneFit(Func<DateTimeOffset, string> tellTime, SceneLimits limits)
{
    /// <summary>How many of the newest happenings stay as long as anything else can go.</summary>
    private const int LastHappenings = 2;

    /// <summary>
    /// How many sentences of one's way stay: where they came from, and the newest. One that says it may be somebody
    /// else stays besides.
    /// </summary>
    private const int LeastMoveLines = 2;

    /// <summary>The sheet the three forms are written from.</summary>
    public SceneSheet Fit(Scene scene)
    {
        var fitting = scene with { Happened = [.. scene.Happened.TakeLast(limits.Happenings)] };
        var maker = new SheetMaker(scene, tellTime, limits);
        var moveLines = limits.MoveLines;
        while (true)
        {
            var sheet = maker.Make(fitting, moveLines);
            if (SceneText.Write(sheet).Length <= limits.TextLetters) return sheet;

            // First whatever isn't there now, then the middle of the ways, and only then whoever is there.
            if (TakeOut(fitting) is { } smaller) fitting = smaller;
            else if (moveLines > LeastMoveLines) moveLines--;
            else if (TakeOutOneWhoIsThere(fitting) is { } smallest) fitting = smallest;
            else return sheet;
        }
    }

    /// <summary>
    /// The scene without the one thing that matters least; none when only whoever is there is left. Whole entries go,
    /// never a field, since a model makes up a field that isn't there.
    /// </summary>
    private static Scene? TakeOut(Scene scene)
    {
        if (scene.Things.LastOrDefault(one => one.NamedBy is SceneSource.RfDetr) is { } guess)
            return Without(scene, guess);
        if (scene.Happened.Count > LastHappenings) return scene with { Happened = [.. scene.Happened.Skip(1)] };
        if (scene.Things.LastOrDefault(one => one.HeldBy is null) is { } thing) return Without(scene, thing);
        if ((FindGone(scene, ScenePresence.SeenLeaving) ?? FindGone(scene, ScenePresence.Gone)) is { } left)
            return Without(scene, left);
        if (FindGone(scene, ScenePresence.MayBeHidden) is { } hidden) return Without(scene, hidden);
        if (scene.Things.Count > 0) return Without(scene, scene.Things[^1]);
        return scene.Happened.Count > 0 ? scene with { Happened = [.. scene.Happened.Skip(1)] } : null;
    }

    /// <summary>The scene with one who is there told of by id and certainty alone; none when nobody is left.</summary>
    private static Scene? TakeOutOneWhoIsThere(Scene scene)
    {
        ISceneEntry? last = scene.Animals.LastOrDefault();
        last ??= scene.People.LastOrDefault(one => one.Certainty is SceneCertainty.Maybe);
        last ??= scene.People.LastOrDefault();
        return last is null ? null : Without(scene, last) with { LeftOut = [last, .. scene.LeftOut] };
    }

    /// <summary>Of those who went this way, the one who was seen the longest ago.</summary>
    private static ISceneEntry? FindGone(Scene scene, ScenePresence way) => scene.People
        .Concat<ISceneEntry>(scene.Animals)
        .Where(one => one.Seen.Presence == way).MinBy(one => one.Seen.LastSeen);

    private static Scene Without(Scene scene, ISceneEntry gone) => scene with
    {
        People = [.. scene.People.Where(one => one.Id != gone.Id)],
        Animals = [.. scene.Animals.Where(one => one.Id != gone.Id)],
        Things = [.. scene.Things.Where(one => one.Id != gone.Id)],
        Moved = [.. scene.Moved.Where(one => one.Id != gone.Id)]
    };
}
