namespace Nagwag.Bench.Cli.Typing.Answering;

/// <summary>Where the AI's answers are written, which must know when one is on its way.</summary>
internal interface IAnswerPlace
{
    /// <summary>A person's line goes to the AI. What the program tells from now on waits for the answer.</summary>
    void BeginAnswer();

    /// <summary>The line didn't go to the AI after all, so nothing waits for an answer.</summary>
    void LeaveAnswer();

    /// <summary>A question the chat asked in the middle of an answer is over.</summary>
    void EndQuestion();
}
