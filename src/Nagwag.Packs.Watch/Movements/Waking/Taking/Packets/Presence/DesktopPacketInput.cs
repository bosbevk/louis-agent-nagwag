using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;

/// <summary>The opt-in local observation input for the simulated desktop packet watch.</summary>
/// <param name="Checkpoints">The most checkpoints each sensor event can take.</param>
/// <param name="FreshFor">How long the still may be used as a local observation.</param>
/// <param name="Observe">Supplies the local observation for this exact still.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record DesktopPacketInput(int Checkpoints, TimeSpan FreshFor,
    Func<EyePhoto, CancellationToken, Task<VisitSubject>> Observe);
