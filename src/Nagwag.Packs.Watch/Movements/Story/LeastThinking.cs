using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Movements.Story;

/// <summary>
/// Asks a model with no thinking. One that always thinks may turn that down as a bad request, and is then asked with
/// the least there is, now and for as long as the chat runs.
/// </summary>
internal sealed class LeastThinking
{
    private ReasoningEffort _effort = ReasoningEffort.None;

    /// <summary>The answer to what is asked with as little thinking as the model takes.</summary>
    /// <param name="ask">Asks it with this much.</param>
    /// <param name="thinksNow">Is told once, when the model turns out to take no request without thinking.</param>
    public async Task<T> AskAsync<T>(Func<ReasoningEffort, Task<T>> ask, Action thinksNow)
    {
        try
        {
            return await ask(_effort);
        }
        catch (ReadingFailedException failed)
            when (failed.Why is ReadingFailure.BadRequest && _effort is ReasoningEffort.None)
        {
            _effort = ReasoningEffort.Low;
            thinksNow();
            return await ask(_effort);
        }
    }
}
