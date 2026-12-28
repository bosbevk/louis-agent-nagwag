namespace Nagwag.Packs.Watch.Movements.Holding;

/// <summary>
/// The ten minutes in which a real camera may take a photo that nobody asked for, while Louis sits beside it. They
/// begin as this is made, and no setting makes them longer.
/// </summary>
/// <param name="clock">The clock they run on.</param>
public sealed class SupervisedTry(TimeProvider clock)
{
    /// <summary>How long it lasts.</summary>
    private static readonly TimeSpan Lasts = TimeSpan.FromMinutes(10);

    private readonly long _beganAt = clock.GetTimestamp();
    private readonly Task _over = Task.Delay(Lasts, clock);

    /// <summary>Whether a real camera may still be asked. It is asked right before each photo.</summary>
    public bool IsRunning => clock.GetElapsedTime(_beganAt) < Lasts;

    /// <summary>
    /// Runs the chat until it ends or the ten minutes do, whatever it is busy with then, and gives whether they did. It
    /// has a thread of its own, since its wait for a line holds the one it runs on.
    /// </summary>
    public async Task<bool> RunAsync(Func<Task> chat)
    {
        var running = Task.Run(chat);
        if (await Task.WhenAny(running, _over) == _over) return true;

        // What it failed with is still the program's to tell.
        await running;
        return false;
    }
}
