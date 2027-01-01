namespace Nagwag.Bench.Cli.Typing;

/// <summary>
/// What the program does about a typed line: what it answers for one that never reaches the AI, and what it puts before
/// one that does. None of it may keep the person waiting.
/// </summary>
internal interface ITypedAnswers
{
    /// <summary>From now on no line and no photo comes by itself.</summary>
    void Quiet();

    /// <summary>From now on they come again.</summary>
    void Listen();

    /// <summary>
    /// Opens this photo with no AI asked, and says no when there is none. With no photo in the chat at all, asking for
    /// the newest is answered here, in words.
    /// </summary>
    bool TryShowPhoto(WhichPhoto which);

    /// <summary>
    /// The line as the AI gets it: what the watchman told since the person's last line stands before it, and with
    /// nothing told it is just the line.
    /// </summary>
    string PutToldBefore(string line);

    /// <summary>
    /// Whether the next line to the AI is answered from the kept events alone, with no tool that needs the Eye. False
    /// comes back where nobody sees to that, and then such a line may not go on.
    /// </summary>
    bool TryKeepToEvents(bool only);

    /// <summary>A line went to the AI, so a yes after it answers no offer any more.</summary>
    void ForgetOffer();

    /// <summary>The Eye can't be read, so what was typed didn't run.</summary>
    void SayEyeIsAway();

    /// <summary>Another Eye answers than the one the chat opened with, which ends the chat.</summary>
    void SayAnotherEye();
}
