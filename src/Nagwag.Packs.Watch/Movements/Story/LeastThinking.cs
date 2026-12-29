using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Movements.Story;

/// <summary>
/// Asks a model with as much thinking as the settings say. One that always thinks may turn down a request without any
/// as a bad one, and is then asked with the least there is, now and for as long as the chat runs.
/// </summary>
/// <param name="effort">How hard it may think.</param>
public sealed class LeastThinking(ReasoningEffort effort)
{
    private ReasoningEffort _effort = effort;

    /// <summary>The answer to what is asked with this much thinking, or the least the model takes.</summary>
    /// <param name="ask">Asks it with this much.</param>
    /// <param name="isTurnedDown">Whether a failure says that the model takes no request made this way.</param>
    /// <param name="thinksNow">Is told once, when the model turns out to take no request without thinking.</param>
    public async Task<T> AskAsync<T>(Func<ReasoningEffort, Task<T>> ask, Func<Exception, bool> isTurnedDown,
        Action? thinksNow = null)
    {
        try
        {
            return await ask(_effort);
        }
        catch (Exception failed) when (_effort is ReasoningEffort.None && isTurnedDown(failed))
        {
            _effort = ReasoningEffort.Low;
            thinksNow?.Invoke();
            return await ask(_effort);
        }
    }

    /// <summary>The same for a picture's reading, whose failure says why itself.</summary>
    internal Task<T> ReadAsync<T>(Func<ReasoningEffort, Task<T>> read, Action thinksNow) => AskAsync(read,
        failed => failed is ReadingFailedException { Why: ReadingFailure.BadRequest }, thinksNow);
}
