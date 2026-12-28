using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Movements.Waking.Told;

/// <summary>Where one thing the person is told came from.</summary>
/// <param name="WokenBy">The sensors that noticed the movement it is about.</param>
/// <param name="Photo">Which kept photo it speaks of; none when it has none that can be opened.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record NewsOrigin(NoticingSensors WokenBy, Guid? Photo = null);
