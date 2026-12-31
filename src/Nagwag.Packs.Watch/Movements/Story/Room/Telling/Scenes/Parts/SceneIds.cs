using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

/// <summary>Hands out the ids of one visit, numbered as they come. None is ever given twice.</summary>
internal sealed class SceneIds
{
    private readonly Dictionary<SceneIdKind, int> _last = [];

    /// <summary>The next id of this kind.</summary>
    public SceneId Take(SceneIdKind kind)
    {
        _last[kind] = _last.GetValueOrDefault(kind) + 1;
        return new SceneId(kind, _last[kind]);
    }
}
