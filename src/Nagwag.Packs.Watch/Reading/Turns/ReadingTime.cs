namespace Nagwag.Packs.Watch.Reading.Turns;

/// <summary>
/// The time one reading has, which stands still while the reading waits for a place at the model. The waiting has a
/// limit of its own, so a server that never gets to it is noticed.
/// </summary>
/// <remarks>
/// A model's client finds the reading it works for with <see cref="Now"/>, so a client that has a queue can stop the
/// time without the reader knowing of it.
/// </remarks>
public sealed class ReadingTime : IDisposable
{
    /// <summary>How long a reading waits for its place in all.</summary>
    public static readonly TimeSpan LongestWait = TimeSpan.FromMinutes(1);

    private static readonly AsyncLocal<ReadingTime?> Current = new();

    private readonly Lock _gate = new();
    private readonly CancellationTokenSource _end;
    private readonly TimeProvider _time;
    private TimeSpan _left;
    private TimeSpan _waitLeft = LongestWait;
    private long _since;
    private bool _isWaiting;
    private bool _isOver;

    /// <summary>Starts the time, for whatever the caller's method asks from here on.</summary>
    internal ReadingTime(TimeSpan longest, TimeProvider time)
    {
        (_left, _time) = (longest, time);
        _since = time.GetTimestamp();
        _end = new CancellationTokenSource(longest, time);
        Current.Value = this;
    }

    /// <summary>The time of the reading that is asked for now; none for a question that is no reading.</summary>
    public static ReadingTime? Now => Current.Value;

    /// <summary>Cancelled once the time or the waiting is up.</summary>
    internal CancellationToken Token => _end.Token;

    /// <summary>Stops the time while the reading waits for its place.</summary>
    public void Pause() => Turn(isWaiting: true);

    /// <summary>Lets the time go on, now that the reading has its place.</summary>
    public void Resume() => Turn(isWaiting: false);

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _isOver = true;
            _end.Dispose();
        }
    }

    /// <summary>Takes what went by off the one limit, and goes on with what is left of the other.</summary>
    private void Turn(bool isWaiting)
    {
        lock (_gate)
        {
            // A call that was left behind may still get its place after the reading is over.
            if (_isOver || _isWaiting == isWaiting) return;

            var now = _time.GetTimestamp();
            var gone = _time.GetElapsedTime(_since, now);
            if (_isWaiting) _waitLeft -= gone;
            else _left -= gone;
            (_since, _isWaiting) = (now, isWaiting);
            var left = isWaiting ? _waitLeft : _left;
            _end.CancelAfter(left > TimeSpan.Zero ? left : TimeSpan.Zero);
        }
    }
}
