namespace Nagwag.Packs.Watch.Movements.Waking.Signs.Ending;

/// <summary>
/// Knows whether a look began since every sensor went quiet and showed clearly who is there. Only such a one says
/// that somebody stayed or went. Whoever holds it lets only one thread in.
/// </summary>
internal sealed class LastLook
{
    /// <summary>How many looks there are at most for it, since a camera may show nothing clearly all night.</summary>
    private const int MostTries = 3;

    private bool _isQuiet;

    /// <summary>Whether the look that runs began in this same quiet.</summary>
    private bool _beganInIt;

    private int _tries;

    /// <summary>Whether one of them showed clearly who is there.</summary>
    public bool IsDone { get; private set; }

    /// <summary>Whether another look may still settle it.</summary>
    public bool MayTry => _isQuiet && _tries < MostTries;

    /// <summary>Takes in whether every sensor is quiet now.</summary>
    public void Hear(bool isQuiet)
    {
        if (isQuiet && !_isQuiet) (_beganInIt, _tries, IsDone) = (false, 0, false);
        _isQuiet = isQuiet;
    }

    /// <summary>A look begins.</summary>
    public void Begin() => _beganInIt = _isQuiet;

    /// <summary>It ended.</summary>
    /// <param name="isClear">Whether its photo showed clearly who is there.</param>
    public void End(bool isClear)
    {
        if (!_beganInIt) return;

        _tries++;
        IsDone |= isClear;
    }
}
