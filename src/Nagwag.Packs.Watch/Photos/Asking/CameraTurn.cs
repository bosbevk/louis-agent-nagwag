namespace Nagwag.Packs.Watch.Photos.Asking;

/// <summary>
/// The camera's one turn, since the Eye takes one picture at a time. Whoever has it asks the camera once, and it comes
/// free again when the Eye has answered, not when the caller leaves.
/// </summary>
/// <param name="limits">How long the Eye has to answer one ask before the turn comes free without it.</param>
/// <param name="clock">What that time runs on.</param>
internal sealed class CameraTurn(PhotoLimits limits, TimeProvider clock)
{
    private readonly SemaphoreSlim _free = new(1, 1);

    /// <summary>The turn, once nobody else has it. Whoever stops waiting never had it.</summary>
    public Task<HeldTurn> TakeAsync(CancellationToken ending) => TakeAsync(_free.WaitAsync, ending);

    /// <summary>The same, waited for in this way, which decides who goes first.</summary>
    private async Task<HeldTurn> TakeAsync(Func<CancellationToken, Task> wait, CancellationToken ending)
    {
        await wait(ending);
        return new HeldTurn(_free, limits, clock);
    }
}
