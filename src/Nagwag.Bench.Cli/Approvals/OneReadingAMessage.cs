using LouisAgent.Core.Usage.Records;

namespace Nagwag.Bench.Cli.Approvals;

/// <summary>
/// Allows one reading of a picture for each message the person types, whatever the model asks for. A yes to a turn of
/// the camera is an answer to the same message, so it allows no second one. The person gets another by asking again.
/// </summary>
/// <remarks>
/// A quota per turn, kept in code, since what a picture shows may talk a model into looking again. The chat numbers
/// each message in the scope it opens for its costs, and this goes by that number: a message nobody numbered can't be
/// told from the one before it, so it gets none.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class OneReadingAMessage
{
    /// <summary>Held while the message is looked at and kept, since a model may ask for two readings at once.</summary>
    private readonly Lock _taking = new();

    /// <summary>The message whose reading was taken last, by its chat and its number there; none at first.</summary>
    private (string Session, int Turn)? _last;

    /// <summary>
    /// Takes the one reading of the message being answered now, or gives false when that is gone, or when nobody says
    /// which message it is.
    /// </summary>
    public bool TryTake()
    {
        if (UsageScope.Current is not { Session: { } session, Turn: { } turn }) return false;

        lock (_taking)
        {
            if (_last == (session, turn)) return false;

            _last = (session, turn);
            return true;
        }
    }
}
