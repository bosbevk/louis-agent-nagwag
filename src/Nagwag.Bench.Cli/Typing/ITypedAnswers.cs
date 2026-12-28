namespace Nagwag.Bench.Cli.Typing;

/// <summary>What happens for a typed line that never reaches the AI. None of it may keep the person waiting.</summary>
internal interface ITypedAnswers
{
    /// <summary>From now on no line and no photo comes by itself.</summary>
    void Quiet();

    /// <summary>From now on they come again.</summary>
    void Listen();

    /// <summary>
    /// Opens the photo the person was offered last. It says no when there is none, and then the line goes to the chat
    /// as any other does.
    /// </summary>
    /// <param name="onlyJustOffered">Whether that offer has to be the last thing the program said.</param>
    bool TryShowPhoto(bool onlyJustOffered);

    /// <summary>A line went to the AI, so a yes after it answers no offer any more.</summary>
    void ForgetOffer();

    /// <summary>The Eye can't be read, so what was typed didn't run.</summary>
    void SayEyeIsAway();

    /// <summary>Another Eye answers than the one the chat opened with, which ends the chat.</summary>
    void SayAnotherEye();
}
