namespace Nagwag.Devices.Drivers.Camera.Heat;

/// <summary>
/// How long one chip has been under the number at which it is cool enough, by what was read of it. Silence never
/// counts as cool.
/// </summary>
internal sealed class CoolSpell(double back)
{
    // When the first cool number came with none since that wasn't, or none while the chip isn't cool.
    private TimeSpan? _since;

    /// <summary>Whether its last number was cool, however short a time that is.</summary>
    public bool IsCool => _since is not null;

    /// <summary>Whether its last number was cool, and it had been so for long enough by then.</summary>
    public bool HasLasted { get; private set; }

    /// <summary>
    /// Takes one more number. The first one after a long enough rest needn't last any more, since the rest did.
    /// </summary>
    public void Take(TimeSpan at, double celsius, bool isRested = false)
    {
        if (celsius >= back)
        {
            End();
            return;
        }

        _since ??= isRested ? at - HeatLimits.CoolingTime : at;
        HasLasted = at - _since >= HeatLimits.CoolingTime;
    }

    /// <summary>Asks for a newer number before this counts again. The time that has passed isn't lost.</summary>
    public void AskAgain() => HasLasted = false;

    /// <summary>Begins anew with the next cool number.</summary>
    public void End() => (_since, HasLasted) = (null, false);
}
