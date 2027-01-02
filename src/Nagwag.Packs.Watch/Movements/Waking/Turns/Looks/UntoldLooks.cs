using Nagwag.Packs.Watch.Movements.Story.Room;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;

/// <summary>
/// Keeps what each look of a visit saw while the person still has to hear of it, so a line that is told later still
/// goes with the photo that shows what it says.
/// </summary>
internal sealed class UntoldLooks
{
    private IReadOnlyDictionary<DateTimeOffset, TurnEnd> _seen = new Dictionary<DateTimeOffset, TurnEnd>();

    /// <summary>
    /// Takes in a new look, and gives what it and those before it saw, by when each photo was taken. A look with
    /// nothing left to tell is let go, and its photo with it.
    /// </summary>
    public IReadOnlyDictionary<DateTimeOffset, TurnEnd> Take(RoomLook look, TurnEnd seen)
    {
        var owed = look.Untold.Where(step => step.MustBeTold).Select(step => step.At).ToHashSet();
        return _seen = new Dictionary<DateTimeOffset, TurnEnd>(_seen.Where(one => owed.Contains(one.Key)))
        {
            [look.At] = seen
        };
    }
}
