namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets;

/// <summary>A burst that runs, whose photos may be over long before a model has read them.</summary>
/// <param name="Taken">Done once it takes no more photos, so the next burst may.</param>
/// <param name="Read">
/// Done once nothing of it runs any more: whether the model's provider had no money left for a packet.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record BurstRun(Task Taken, Task<bool> Read)
{
    /// <summary>Done once its line is in the log, which waits for the person finder and holds up nothing.</summary>
    public Task Written { get; init; } = Task.CompletedTask;

    /// <summary>One that never began.</summary>
    public static BurstRun None { get; } = Whole(Task.FromResult(false));

    /// <summary>One that ends as a whole.</summary>
    public static BurstRun Whole(Task<bool> run) => new(run, run);
}
