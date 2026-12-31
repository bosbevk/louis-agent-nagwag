using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;

/// <summary>Where one of a scene was in one photo.</summary>
/// <param name="At">When the photo was taken, in UTC.</param>
/// <param name="Area">Their box; none when that photo doesn't show them, which doesn't say that they had gone.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SeenPoint(DateTimeOffset At, ViewArea? Area);
