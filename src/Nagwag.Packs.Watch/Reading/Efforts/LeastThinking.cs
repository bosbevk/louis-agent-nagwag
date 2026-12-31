using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Reading.Efforts;

/// <summary>
/// Asks a model with as much thinking as the settings say. One that always thinks may turn down a request without any
/// as a bad one, and is then asked with the least there is. Once that worked, it is for as long as the chat runs.
/// </summary>
/// <param name="effort">How hard it may think.</param>
public sealed class LeastThinking(ReasoningEffort effort)
{
    private ReasoningEffort _effort = effort;

    /// <summary>
    /// How a model is asked for every reading under these limits; none when they leave that to each reading.
    /// </summary>
    internal static LeastThinking? For(ReadingLimits limits) =>
        limits.Effort is { } effort ? new LeastThinking(effort) : null;

    /// <summary>The answer to what is asked with this much thinking, or the least the model takes.</summary>
    /// <param name="ask">Asks it with this much.</param>
    /// <param name="isTurnedDown">Whether a failure says that the model takes no request made this way.</param>
    /// <param name="thinksNow">Is told once, when the model turns out to take no request without thinking.</param>
    public async Task<T> AskAsync<T>(Func<ReasoningEffort, Task<T>> ask, Func<Exception, bool> isTurnedDown,
        Action? thinksNow = null)
    {
        // Another request may run beside this one and learn it first, so each goes by the effort it began with.
        var effort = _effort;
        try
        {
            return await ask(effort);
        }
        catch (Exception failed) when (effort is ReasoningEffort.None && isTurnedDown(failed))
        {
            var answer = await ask(ReasoningEffort.Low);
            // Only now is it known that the thinking was what the model minded, and not the request itself.
            var isNew = _effort is ReasoningEffort.None;
            _effort = ReasoningEffort.Low;
            if (isNew) thinksNow?.Invoke();
            return answer;
        }
    }

    /// <summary>The same for a picture's reading, whose failure says why itself.</summary>
    internal Task<T> ReadAsync<T>(Func<ReasoningEffort, Task<T>> read, Action? thinksNow = null) => AskAsync(read,
        failed => failed is ReadingFailedException { Why: ReadingFailure.BadRequest }, thinksNow);
}
