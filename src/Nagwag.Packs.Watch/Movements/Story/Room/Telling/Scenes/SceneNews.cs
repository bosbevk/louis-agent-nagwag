using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;

/// <summary>Whom the person wasn't told of yet, and since when, in UTC.</summary>
/// <param name="At">Since when.</param>
/// <param name="Who">Whom it is about; none when it is about nobody of the scene.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneNews(DateTimeOffset At, SceneId? Who)
{
    /// <summary>What happened, when that is about nobody. Of anybody else the happenings say it.</summary>
    public SceneHappening? What { get; init; }
}
