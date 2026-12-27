using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Pictures;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Bench.Testing.Evals;

/// <summary>A conversation to measure the bench's agent by: where the camera faces at first, and its turns.</summary>
/// <param name="Id">Its name in the eval file and in a run's file, in small letters, digits and hyphens.</param>
/// <param name="Facing">Where the camera faces before the first turn.</param>
/// <param name="Turns">What the person types, one after another, in one chat.</param>
public sealed record EvalConversation(string Id, AimAngles Facing, IReadOnlyList<EvalTurn> Turns)
{
    /// <summary>
    /// What the Eye stands in from the first turn on. Unless the file says otherwise it has noticed someone, or it
    /// would neither turn nor take a picture.
    /// </summary>
    public EyeScene Scene { get; init; } = EyeScene.SomeoneNoticed;

    /// <summary>
    /// The picture that stands before the camera, which a play of this conversation may send to a model to be read.
    /// With none, no picture goes to a model, whatever the person's own settings say.
    /// </summary>
    public EvalPicture? Picture { get; init; }

    /// <summary>
    /// How often it is played. A model answers differently each time, so once would say little.
    /// </summary>
    public int Repeats { get; init; } = 10;

    /// <summary>
    /// Everything a judge is asked of it, over all its turns. It is no property, since an eval file could then hold one
    /// by its name, and nobody would say that it goes unread.
    /// </summary>
    public IEnumerable<string> FindCriteria() => Turns.SelectMany(turn => turn.Criteria);
}
