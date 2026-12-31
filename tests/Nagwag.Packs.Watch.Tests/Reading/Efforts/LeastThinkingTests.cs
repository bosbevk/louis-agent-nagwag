using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Tests.Reading.Efforts;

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

    /// <summary>Of two requests side by side the later one is asked again too, though the first learned it.</summary>
    [Test]
    public async Task TwoSideBySide_AreBothAskedAgain()
    {
        var thinking = new LeastThinking(ReasoningEffort.None);
        var (told, later) = (0, new TaskCompletionSource());
        var second = thinking.ReadAsync(async effort =>
        {
            if (effort is ReasoningEffort.None) await later.Task;
            return await AnswerAsync(effort);
        }, () => told++);

        var first = await thinking.ReadAsync(AnswerAsync, () => told++);
        later.SetResult();

        Assert.That((first, await second, told), Is.EqualTo((ReasoningEffort.Low, ReasoningEffort.Low, 1)));

        static Task<ReasoningEffort> AnswerAsync(ReasoningEffort effort) => effort is not ReasoningEffort.None
            ? Task.FromResult(effort)
            : Task.FromException<ReasoningEffort>(new ReadingFailedException(ReadingFailure.BadRequest));
    }
}
