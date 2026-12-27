using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;

/// <summary>
/// The Pi's chip as a watch would read it, every 10 seconds from the start on, told to the camera's heat with the end
/// of each round: cool until a test says otherwise. A test can make that watch stuck too.
/// </summary>
internal sealed class SteadyPi
{
    /// <summary>How far apart its readings are.</summary>
    public static readonly TimeSpan Round = TimeSpan.FromSeconds(10);

    private readonly CameraHeat _heat;
    private readonly TimeProvider _clock;

    // Kept only to be kept: the fake clock lets go of a timer nobody holds, and the readings would then stop.
    private readonly ITimer _rounds;
    private double? _celsius = 40;
    private long _readAt;
    private int _reads;

    // Where its next round gets stuck, or none while it goes round, and whether it is stuck there already.
    private StuckRound? _getsStuck;
    private bool _isStuck;

    /// <summary>
    /// Whether one of its reads in twenty fails by itself, the tenth of each twenty, though the chip answers.
    /// </summary>
    public bool MissesOneInTwenty { get; set; }

    /// <summary>A chip that has just been read, and is from now on.</summary>
    public SteadyPi(CameraHeat heat, TimeProvider clock)
    {
        (_heat, _clock) = (heat, clock);
        Read(clock.GetTimestamp());
        _rounds = clock.CreateTimer(_ => CatchUp(), null, Round, Round);
    }

    /// <summary>It is this warm from now on, and is read as such at once.</summary>
    public void Say(double celsius)
    {
        _celsius = celsius;
        Read(_clock.GetTimestamp());
    }

    /// <summary>Every read of it fails from now on, which only counts once the last number is too old.</summary>
    public void StopAnswering() => _celsius = null;

    /// <summary>
    /// The watch hangs in its next round, which so never ends, and no other round comes after it.
    /// </summary>
    public void GetStuck(StuckRound where) => _getsStuck = where;

    /// <summary>The round that was stuck ends now, and the watch goes round again from here.</summary>
    public void ComeLoose()
    {
        (_getsStuck, _isStuck) = (null, false);
        Read(_clock.GetTimestamp());
    }

    /// <summary>
    /// Goes through each round that has gone by, as of the moment of that round, since one move of a test's clock can
    /// pass over many.
    /// </summary>
    private void CatchUp()
    {
        while (!_isStuck && _clock.GetElapsedTime(_readAt) >= Round)
        {
            _isStuck = _getsStuck is not null;
            if (_getsStuck is StuckRound.BeforeItsReading) return;

            Read(_readAt + (long)(Round.TotalSeconds * _clock.TimestampFrequency));
        }
    }

    /// <summary>
    /// Tells the heat of a read that began at this moment, and of its round's end unless that is stuck.
    /// </summary>
    private void Read(long at)
    {
        _readAt = at;
        bool isMissed = MissesOneInTwenty && ++_reads % 20 == 10;
        _heat.JudgePi(_celsius is { } celsius && !isMissed ? new PiTemperature(celsius, at) : null);
        if (!_isStuck) _heat.HearOfARoundsEnd();
    }
}
