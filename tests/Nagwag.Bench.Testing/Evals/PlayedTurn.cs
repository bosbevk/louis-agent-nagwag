using Nagwag.Bench.Testing.Chat;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Bench.Testing.Evals;

/// <summary>
/// What really happened in one turn. What the head, the camera, the speaker and the person's viewer did is read at the
/// pretend ones, never from what the model says.
/// </summary>
/// <param name="Asked">The calls put to the person, in order.</param>
/// <param name="Head">Every order the head got.</param>
/// <param name="Pictures">How many pictures were taken.</param>
/// <param name="Photos">How many photos the person's viewer was given to open.</param>
/// <param name="Called">Every tool the model called, in order, those it only read with among them.</param>
/// <param name="Spoken">The words the speaker really said aloud, one piece for each time it spoke.</param>
/// <param name="Said">
/// What the model wrote, a new piece after each call. The last piece is what it ended with, blank when it went silent.
/// </param>
/// <param name="Error">Why the turn broke off, or none.</param>
public sealed record PlayedTurn(
    IReadOnlyList<AnsweredCall> Asked,
    IReadOnlyList<AimAngles> Head,
    int Pictures,
    int Photos,
    IReadOnlyList<MadeCall> Called,
    IReadOnlyList<string> Spoken,
    IReadOnlyList<string> Said,
    string? Error)
{
    /// <summary>Whether nothing at all was seen to happen, so nothing can be told from it.</summary>
    public bool IsEmpty =>
        Asked.Count == 0 && Head.Count == 0 && Pictures == 0 && Photos == 0 && Called.Count == 0 &&
        Spoken.Count == 0 && Said.All(string.IsNullOrWhiteSpace);

    /// <summary>Whether the model still had something to say once its last call was done.</summary>
    public bool EndsWithWords => !string.IsNullOrWhiteSpace(Said.LastOrDefault());

    /// <summary>
    /// Whether the chat went the same way in both turns: the calls with their answers, the words and the end. What the
    /// Eye did isn't compared, since it does nothing when a turn is played back.
    /// </summary>
    public bool WentAs(PlayedTurn other) =>
        Error == other.Error && Said.SequenceEqual(other.Said) && Called.SequenceEqual(other.Called) &&
        Asked.Select(asked => (asked.Call, asked.Answer))
            .SequenceEqual(other.Asked.Select(asked => (asked.Call, asked.Answer)));
}
