namespace Nagwag.Bench.Cli.Typing;

/// <summary>What happens for a typed line that never reaches the AI. None of it may keep the person waiting.</summary>
internal interface ITypedAnswers
{
    /// <summary>From now on no line and no photo comes by itself.</summary>
    void Quiet();

    /// <summary>From now on they come again.</summary>
    void Listen();

    /// <summary>The Eye can't be read, so what was typed didn't run.</summary>
    void SayEyeIsAway();

    /// <summary>Another Eye answers than the one the chat opened with, which ends the chat.</summary>
    void SayAnotherEye();
}
