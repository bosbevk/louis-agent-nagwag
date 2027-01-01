using Microsoft.Extensions.AI;

namespace Nagwag.Packs.Watch.Reading.Failures;

/// <summary>An answer that has to be whole to count.</summary>
internal static class WholeAnswer
{
    /// <summary>The words of this answer, once the model came to the end of it.</summary>
    /// <exception cref="ReadingFailedException">It was refused, or it ran out of room.</exception>
    public static string WholeTextOf(ChatResponse answer)
    {
        if (answer.FinishReason == ChatFinishReason.ContentFilter)
            throw new ReadingFailedException(ReadingFailure.Refused);
        if (answer.FinishReason == ChatFinishReason.Length)
            throw new ReadingFailedException(ReadingFailure.CutShort);

        return answer.Text;
    }
}
