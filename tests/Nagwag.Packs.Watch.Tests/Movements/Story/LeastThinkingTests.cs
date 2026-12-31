using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Tests.Movements.Story;

/// <summary>What is learned from a model that turns down a request without any thinking.</summary>
public sealed class LeastThinkingTests
{
    /// <summary>
    /// Only an answer shows that the thinking was what the model minded, so a second try that fails teaches nothing.
    /// </summary>
    [TestCase(true, ReasoningEffort.Low)]
    [TestCase(false, ReasoningEffort.None)]
    public async Task TheLeast_IsRememberedOnlyOnceItWorked(bool works, ReasoningEffort next)
    {
        var thinking = new LeastThinking(ReasoningEffort.None);
        var told = 0;
        try
        {
            await thinking.ReadAsync(AnswerAsync, () => told++);
        }
        catch (ReadingFailedException)
        {
            // The second try's own failure, which goes on to whoever asked.
        }

        var asked = await thinking.ReadAsync(Task.FromResult);

        Assert.That((asked, told), Is.EqualTo((next, works ? 1 : 0)));

        /// <summary>Turns down no thinking, and answers the second try when it works.</summary>
        Task<ReasoningEffort> AnswerAsync(ReasoningEffort effort) => effort is not ReasoningEffort.None && works
            ? Task.FromResult(effort)
            : Task.FromException<ReasoningEffort>(new ReadingFailedException(ReadingFailure.BadRequest));
    }
}
