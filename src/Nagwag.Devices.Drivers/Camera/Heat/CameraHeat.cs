using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Power;
using Nagwag.Devices.Drivers.Camera.Heat.Telling;

namespace Nagwag.Devices.Drivers.Camera.Heat;

/// <summary>
/// What everybody at the camera knows of its heat, kept in one place: whoever starts its program, takes its photos or
/// reads the Pi's chip says so here, and whoever wants to know what the camera may do asks here. One camera has one.
/// </summary>
/// <remarks>
/// Monitor object: each call is one step under its lock and takes its moment there, so the rule hears things in the
/// order they happen. It calls nobody under that lock, so whoever holds a lock of its own may still ask it.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class CameraHeat(HeatLimits limits, TimeProvider clock)
{
    private readonly Lock _gate = new();
    private readonly HeatRule _rule = new(limits);
    private readonly ClosingWatch _closing = new();

    // It hears what the rule hears, and what the rule said. The rule never asks it.
    private readonly WarmthNotes _notes = new(limits, clock);

    // The rule counts from one moment, whichever it is.
    private readonly long _madeAt = clock.GetTimestamp();

    // Done once the heat watch's first round is over. Whoever waited goes on elsewhere, never on the watch's thread.
    private readonly TaskCompletionSource _firstRound = new(TaskCreationOptions.RunContinuationsAsynchronously);

    // The camera's programs that began and aren't over yet.
    private int _running;

    // How many beginnings and ends of those programs it has heard of.
    private int _heard;

    // When an open camera was last closed because of its heat, as a timestamp of the clock's, or none.
    private long? _closedForHeatAt;

    // When the heat watch last finished a round, as a timestamp of the clock's, or none before its first.
    private long? _roundEndedAt;

    /// <summary>
    /// What the camera may do now, or none while nobody can tell how warm it is, or nobody watches its heat.
    /// </summary>
    internal HeatStage? JudgeNow()
    {
        lock (_gate)
            return Note(_rule.JudgeAt(Now()));
    }

    /// <summary>Takes one more reading of the Pi's chip, or none, and says what the camera may do.</summary>
    internal HeatStage? JudgePi(PiTemperature? read)
    {
        lock (_gate)
        {
            var at = read is null ? Now() : TimeAt(read.ReadBeganAt);
            var stage = _rule.JudgePi(at, read?.Celsius);
            _notes.HearThePi(at, read?.Celsius);
            return Note(stage);
        }
    }

    /// <summary>
    /// Takes what the camera's chip said with a photo that has just come, or none once that counts as a lost reading,
    /// and says what the camera may do.
    /// </summary>
    internal HeatStage? JudgeCamera(double? celsius)
    {
        lock (_gate)
        {
            var now = Now();
            var stage = _rule.JudgeCamera(now, celsius);
            _notes.HearAPhoto(now, celsius);
            return Note(stage);
        }
    }

    /// <summary>
    /// Takes what the camera's chip had said with a photo that failed, or none, and whether its program had the camera
    /// at all, and says what the camera may do. It never makes that more.
    /// </summary>
    internal HeatStage? JudgeFailedPhoto(double? celsius, bool hadTheCamera)
    {
        lock (_gate)
        {
            var now = Now();
            var stage = _rule.JudgeFailedPhoto(now, celsius, hadTheCamera);
            _notes.HearAFailedPhoto(now, celsius);
            return Note(stage);
        }
    }

    /// <summary>Hears that a program of the camera is about to begin, for a photo or to stay open.</summary>
    internal void BeginProgram()
    {
        lock (_gate)
        {
            _running++;
            _heard++;
            var now = Now();

            // The rest ends here, so one that was long enough is heard of now, whether or not a look saw it.
            _notes.HearTheRest(_rule.RestAt(now));
            _rule.WakeCamera(now);
            _notes.HearAProgramBegin();
        }
    }

    /// <summary>
    /// Hears that a program is over, once for each it heard begin, however that ended. One that couldn't be ended is
    /// over too, and whoever looks at the camera says that it is still held.
    /// </summary>
    internal void EndProgram()
    {
        lock (_gate)
        {
            _running--;
            _heard++;
            _closing.HearTheEnd(Now());
        }
    }

    /// <summary>Hears that an open camera is being closed because of what it said here, from this moment on.</summary>
    internal void HearOfAClosingForHeat()
    {
        lock (_gate)
            _closedForHeatAt = clock.GetTimestamp();
    }

    /// <summary>
    /// When the heat last closed an open camera, as a timestamp of the device's own clock, or none. It was in use until
    /// then, whether or not anybody waited for a picture.
    /// </summary>
    internal long? ClosedForHeatAt => Locked(() => _closedForHeatAt);

    /// <summary>Hears that the heat watch has just finished a round, whatever it could read in it.</summary>
    internal void HearOfARoundsEnd()
    {
        lock (_gate)
            _roundEndedAt = clock.GetTimestamp();

        // Said only once the moment is kept, so whoever waited for it finds a camera that is watched.
        _firstRound.TrySetResult();
    }

    /// <summary>Done once the heat watch has finished its first round, whatever it could read in it.</summary>
    internal Task FirstRoundEnded => _firstRound.Task;

    /// <summary>
    /// When the heat watch last finished a round, as a timestamp of the device's own clock, or none before its first. A
    /// watch that is stuck moves it no further, so its age says whether anybody still watches.
    /// </summary>
    internal long? LastRoundEndedAt => Locked(() => _roundEndedAt);

    /// <summary>Hears that a port of the camera holds a program it couldn't end.</summary>
    internal void HearOfAHeldProgram()
    {
        lock (_gate)
            _closing.HearOfAHeldProgram();
    }

    /// <summary>
    /// Whether the camera can't be closed: a program of it wouldn't end, or it stays on with none there. It lasts until
    /// a look has seen the camera off.
    /// </summary>
    internal bool WontClose => Locked(() => _closing.WontClose);

    /// <summary>Whether it is still on though its programs are all gone, which is one way it can't be closed.</summary>
    internal bool IsLeftOn => Locked(() => _closing.IsLeftOn);

    /// <summary>
    /// Whether anybody can see if the camera is off. It only tells: what the camera may do goes by its rest, which a
    /// camera nobody sees never has.
    /// </summary>
    internal bool SeesTheCameraOff => Locked(() => _notes.SeesTheCameraOffAt(Now()));

    /// <summary>
    /// Hears that somebody is about to look whether the camera is off. Only after this may they read its power and
    /// whether its port holds a child.
    /// </summary>
    internal CameraLook BeginLook()
    {
        lock (_gate)
            return new CameraLook(_heard);
    }

    /// <summary>
    /// Whether none of the camera's programs is there and none has been since that look began, so a camera program on
    /// the board is somebody else's.
    /// </summary>
    internal bool HasBeenIdleSince(CameraLook look)
    {
        lock (_gate)
            return _running == 0 && look.HeardBefore == _heard;
    }

    /// <summary>
    /// Takes what that look found, as of now, and whether the camera is on because of somebody else's program. One that
    /// a program began or ended in the middle of says nothing of the camera now, so it counts for nothing.
    /// </summary>
    internal void TakeLook(CameraLook look, CameraPowerStatus power, bool holdsAChild, bool isSomebodyElses = false)
    {
        lock (_gate)
        {
            var now = Now();
            bool isOfNow = look.HeardBefore == _heard;
            bool isProgramGone = _running == 0 && !holdsAChild;
            _notes.HearALook(now, power, isSeenOff: isOfNow && isProgramGone && power is CameraPowerStatus.Off);
            if (!isOfNow) return;

            bool wasResting = _rule.RestAt(now) is not null;
            _rule.TakeLook(now, power, isProgramGone);
            _notes.HearTheRest(_rule.RestAt(now), wasResting && power is CameraPowerStatus.NotKnown);

            // While a program is there the camera is on because of it, so its power says nothing of its closing.
            if (holdsAChild) _closing.HearOfAHeldProgram();
            if (isProgramGone) _closing.TakeLook(now, power, isSomebodyElses);
        }
    }

    /// <summary>How long the camera has rested by now, or none while it doesn't, or nobody can tell.</summary>
    internal TimeSpan? RestNow()
    {
        lock (_gate)
            return _rule.RestAt(Now());
    }

    /// <summary>
    /// Whether a camera that was stopped, too hot or with nobody able to tell, may take one photo now, to read how warm
    /// it is and for nobody else. It never may while nobody watches its heat.
    /// </summary>
    internal bool IsCoolingPhotoDue => Locked(() => IsWatched && _rule.IsCoolingPhotoDueAt(Now()));

    /// <summary>
    /// Whether the next try of a camera that only fails must wait, since neither the Pi nor its photos say how warm the
    /// tries make it. It waits until somebody has seen the camera off for ten minutes, or the Pi can be read again.
    /// </summary>
    internal bool HoldsBackATry
    {
        get
        {
            lock (_gate)
            {
                // A rest that nobody watches is none, as after a stop.
                var now = Now();
                bool hasRested = IsWatched && _rule.RestAt(now) >= HeatLimits.RestAfterStop;
                return _rule.IsBlindAt(now) && !hasRested;
            }
        }
    }

    /// <summary>Hears that nobody watches the camera's heat, nor will until the device starts again.</summary>
    internal void HearThatNobodyWatches()
    {
        lock (_gate)
            _notes.HearThatNobodyWatches();
    }

    /// <summary>
    /// How warm both chips are, the limits they are held to, what the camera may do and its last stop, all of one
    /// moment.
    /// </summary>
    internal WarmthReply ReadWarmth()
    {
        lock (_gate)
        {
            // One hold for all of it, or a round in between could put a cool number beside a stop.
            var now = Now();
            var stage = Note(_rule.JudgeAt(now));
            return _notes.TellAt(now, stage, isProgramThere: _running > 0);
        }
    }

    /// <summary>Reads one thing of this object's own under its lock, and calls nobody else there.</summary>
    private T Locked<T>(Func<T> read)
    {
        lock (_gate)
            return read();
    }

    /// <summary>
    /// Whether the heat watch finished a round lately, asked under the lock. One that is stuck, gone or never began
    /// doesn't watch.
    /// </summary>
    private bool IsWatched =>
        _roundEndedAt is { } ended && clock.GetElapsedTime(ended) <= HeatLimits.LongestUnwatched;

    /// <summary>
    /// What the rule has just said, noted under the lock, but none in place of cool while nobody watches: a cool answer
    /// that nobody keeps up is not known.
    /// </summary>
    private HeatStage? Note(HeatStage? stage)
    {
        _notes.HearTheStage(stage);
        return stage is HeatStage.Normal && !IsWatched ? null : stage;
    }

    /// <summary>This moment as the rule counts it, taken under the lock.</summary>
    private TimeSpan Now() => TimeAt(clock.GetTimestamp());

    /// <summary>A moment of the clock as the rule counts it.</summary>
    private TimeSpan TimeAt(long timestamp) => clock.GetElapsedTime(_madeAt, timestamp);
}
