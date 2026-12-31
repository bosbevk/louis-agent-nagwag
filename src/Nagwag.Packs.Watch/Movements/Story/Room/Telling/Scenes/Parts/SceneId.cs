using System.Globalization;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

/// <summary>What one of a scene is called in it, such as P1.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneId(SceneIdKind Kind, int Number)
{
    /// <summary>The id as it stands in every form.</summary>
    public string Tell() => $"{Kind.Wire()}{Number.ToString(CultureInfo.InvariantCulture)}";
}
