namespace Nagwag.Packs.Watch.Reading.Turns;

/// <summary>
/// Marks the questions of a movement's first look, so a model that answers one at a time takes them before all others
/// that wait. Whoever comes is told of first, and a packet or the AI's words wait until that look is done.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public static class FirstInLine
{
    private static readonly AsyncLocal<Task?> Marked = new();

    /// <summary>The first look that is asked for now, done when that is; none for any other question.</summary>
    public static Task? Look => Marked.Value is { IsCompleted: false } look ? look : null;

    /// <summary>Does this with all its questions marked. Nothing the caller does afterwards is.</summary>
    /// <param name="ask">What asks them.</param>
    /// <param name="rest">
    /// What of them is still open once it gave its answer, for which all others wait too; left out, nothing is.
    /// </param>
    public static async Task<T> RunAsync<T>(Func<Task<T>> ask, Func<T, Task?>? rest = null)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        // Set in here and nowhere else, since it ends with this method for whoever called it.
        Marked.Value = done.Task;
        Task? open = null;
        try
        {
            var answer = await ask().ConfigureAwait(false);
            open = rest?.Invoke(answer);
            return answer;
        }
        finally
        {
            _ = EndAsync(open ?? Task.CompletedTask, done);
        }
    }

    /// <summary>The look is done once this is, however it ends.</summary>
    private static async Task EndAsync(Task open, TaskCompletionSource done)
    {
        await open.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        done.SetResult();
    }
}
