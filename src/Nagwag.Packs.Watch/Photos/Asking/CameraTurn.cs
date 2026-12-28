namespace Nagwag.Packs.Watch.Photos.Asking;

/// <summary>
/// The camera's one turn, since the Eye takes one picture at a time. Whoever has it asks the camera once, and it comes
/// free again when the Eye has answered, not when the caller leaves. A photo a person asked for goes first: while one
/// is on its way, its waits between two asks too, no photo by itself gets the turn.
/// </summary>
/// <param name="limits">How long the Eye has to answer one ask before the turn comes free without it.</param>
/// <param name="clock">What that time runs on.</param>
internal sealed class CameraTurn(PhotoLimits limits, TimeProvider clock)
{
    private readonly SemaphoreSlim _free = new(1, 1);
    private readonly Lock _gate = new();

    /// <summary>How many photos a person asked for are on their way.</summary>
    private int _people;

    /// <summary>Done when the last of them is over; none while no person asks.</summary>
    private TaskCompletionSource? _peopleDone;

    /// <summary>The turn, once nobody else has it. Whoever stops waiting never had it.</summary>
    public Task<HeldTurn> TakeAsync(CancellationToken ending) => TakeAsync(_free.WaitAsync, ending);

    /// <summary>The same for a photo by itself, which also waits until no person's photo is on its way.</summary>
    public Task<HeldTurn> TakeBehindPeopleAsync(CancellationToken ending) =>
        TakeAsync(WaitBehindPeopleAsync, ending);

    /// <summary>A person's photo is on its way. When it is over, say so with <see cref="NoteDone"/>.</summary>
    public void NotePerson()
    {
        lock (_gate)
        {
            if (_people++ == 0)
                _peopleDone = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    /// <summary>A person's photo is over, however it ended.</summary>
    public void NoteDone()
    {
        lock (_gate)
        {
            if (--_people > 0) return;

            _peopleDone?.SetResult();
            _peopleDone = null;
        }
    }

    /// <summary>The same, waited for in this way, which decides who goes first.</summary>
    private async Task<HeldTurn> TakeAsync(Func<CancellationToken, Task> wait, CancellationToken ending)
    {
        await wait(ending);
        return new HeldTurn(_free, limits, clock);
    }

    /// <summary>
    /// Waits for the turn, and passes it on when a person's photo is on its way by the time it comes. It waits for the
    /// last of those to be over before it tries again, so it never goes round for nothing.
    /// </summary>
    private async Task WaitBehindPeopleAsync(CancellationToken ending)
    {
        while (true)
        {
            await (FindPeopleWait()?.WaitAsync(ending) ?? Task.CompletedTask);
            await _free.WaitAsync(ending);
            if (FindPeopleWait() is null) return;

            _free.Release();
        }
    }

    /// <summary>What ends when no person's photo is on its way any more; none when none is now.</summary>
    private Task? FindPeopleWait()
    {
        lock (_gate) return _peopleDone?.Task;
    }
}
