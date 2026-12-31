namespace Nagwag.Bench.Cli.Telling.Drawing.Answers.Waiting;

/// <summary>
/// The texts that wait while the AI answers, in their order, and how long the first that warns may still wait.
/// </summary>
/// <param name="clock">The time.</param>
/// <param name="onTime">Is called, on another thread, each time a text that warns has waited long enough.</param>
internal sealed class HeldTexts(TimeProvider clock, Action onTime) : IDisposable
{
    // It has no lock of its own: whoever holds it has one.

    /// <summary>How long a person who is there, a doubt or a failed look waits for the end of an answer.</summary>
    internal static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(5);

    /// <summary>
    /// How long it then still waits for the end of a row, or for what another helper sees in the same photo.
    /// </summary>
    internal static readonly TimeSpan LongestExtra = TimeSpan.FromSeconds(1);

    private readonly List<HeldText> _texts = [];
    private ITimer? _timer;
    private long _since;

    /// <summary>Whether what waited is on its way to the framework, so what comes now goes behind it.</summary>
    private bool _isGivingBack;

    /// <summary>Whether a person's line is with the AI, so what comes meanwhile waits here.</summary>
    public bool IsAnswering { get; set; }

    /// <summary>Whether one that warns has waited long enough for the answer to end, and is all there.</summary>
    public bool IsDue => HasWaited(LongestWait) && (IsLate || _texts.FindLast(IsWarning) is { Text.HasMore: false });

    /// <summary>Whether it has waited as long as any may.</summary>
    public bool IsLate => HasWaited(LongestWait + LongestExtra);

    /// <summary>Has this one wait after all that wait already, unless nothing has to.</summary>
    public bool TryAdd(HeldText held)
    {
        if (!IsAnswering && !_isGivingBack) return false;

        _texts.Add(held);
        NoteTime();
        return true;
    }

    /// <summary>Puts this in the place of one that still waits.</summary>
    public bool TryChange(HeldText held, ChatText next)
    {
        var isChanged = held.TryChange(next);
        // It may warn only in its newer words.
        if (isChanged) NoteTime();
        return isChanged;
    }

    /// <summary>Whether whoever asks is now to give all of them back, one by one.</summary>
    public bool TryBeginGiving()
    {
        if (_isGivingBack || _texts.Count == 0) return false;

        _isGivingBack = true;
        return true;
    }

    /// <summary>Takes the next one to give back; none once none waits, or an answer has begun again.</summary>
    public HeldText? TakeNext()
    {
        _isGivingBack = !IsAnswering && _texts.Count > 0;
        return _isGivingBack ? Take(1)[0] : null;
    }

    /// <summary>Takes the texts up to the last that warns, so the times on the screen stay in order.</summary>
    public IReadOnlyList<HeldText> TakeWarnings() => Take(_texts.FindLastIndex(IsWarning) + 1);

    /// <summary>Takes all of them.</summary>
    public IReadOnlyList<HeldText> TakeAll() => Take(_texts.Count);

    /// <summary>Stops the count.</summary>
    public void Dispose()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private static bool IsWarning(HeldText held) => held.Text.IsWarning;

    private void NoteTime()
    {
        if (_timer is not null || !_texts.Exists(IsWarning)) return;

        _since = clock.GetTimestamp();
        _timer = clock.CreateTimer(_ => onTime(), null, LongestWait, LongestExtra);
    }

    private bool HasWaited(TimeSpan time) => _timer is not null && clock.GetElapsedTime(_since) >= time;

    private List<HeldText> Take(int count)
    {
        var taken = _texts[..count];
        _texts.RemoveRange(0, count);
        foreach (var held in taken) held.IsWaiting = false;
        if (!_texts.Exists(IsWarning)) Dispose();
        return taken;
    }
}
