namespace Nagwag.Bench.Cli.Telling.Drawing.Answers.Waiting;

/// <summary>
/// The texts that wait while the AI answers, in their order, and how long each may still wait.
/// </summary>
/// <param name="clock">The time.</param>
/// <param name="onTime">Is called, on another thread, each time a text has waited long enough.</param>
internal sealed class HeldTexts(TimeProvider clock, Action onTime) : IDisposable
{
    // It has no lock of its own: whoever holds it has one.

    /// <summary>How long a person who is there, a doubt or a failed look waits for the end of an answer.</summary>
    internal static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(5);

    /// <summary>How long any other news waits for it. With the extra below that is fifteen seconds at most.</summary>
    internal static readonly TimeSpan LongestNewsWait = TimeSpan.FromSeconds(14);

    /// <summary>
    /// How long it then still waits for the end of a row, or for what another helper sees in the same photo.
    /// </summary>
    internal static readonly TimeSpan LongestExtra = TimeSpan.FromSeconds(1);

    private readonly List<HeldText> _texts = [];
    private ITimer? _timer;

    /// <summary>Whether what waited is on its way to the framework, so what comes now goes behind it.</summary>
    private bool _isGivingBack;

    /// <summary>Whether a person's line is with the AI, so what comes meanwhile waits here.</summary>
    public bool IsAnswering { get; set; }

    /// <summary>Whether one has waited long enough for the answer to end, and is all there.</summary>
    public bool IsDue => CountDue(TimeSpan.Zero) is > 0 and var count &&
                         (IsLate || _texts[..count].FindLast(IsWarning) is not { Text.HasMore: true });

    /// <summary>Whether one has waited as long as it may.</summary>
    public bool IsLate => CountDue(LongestExtra) > 0;

    /// <summary>Has this one wait after all that wait already, unless nothing has to.</summary>
    public bool TryAdd(HeldText held)
    {
        if (!IsAnswering && !_isGivingBack) return false;

        held.Since = clock.GetTimestamp();
        _texts.Add(held);
        NoteTime(held);
        return true;
    }

    /// <summary>Puts this in the place of one that still waits.</summary>
    public bool TryChange(HeldText held, ChatText next)
    {
        var isChanged = held.TryChange(next);
        // It may warn only in its newer words.
        if (isChanged) NoteTime(held);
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

    /// <summary>Takes the texts that are due and all before them, so the times on the screen stay in order.</summary>
    public IReadOnlyList<HeldText> TakeDue() => Take(CountDue(TimeSpan.Zero));

    /// <summary>Takes all of them.</summary>
    public IReadOnlyList<HeldText> TakeAll() => Take(_texts.Count);

    /// <summary>Stops the count.</summary>
    public void Dispose()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private static bool IsWarning(HeldText held) => held.Text.IsWarning;

    private void NoteTime(HeldText held)
    {
        held.WarnsSince = IsWarning(held) ? held.WarnsSince ?? clock.GetTimestamp() : null;
        SetTimer();
    }

    /// <summary>Has the count end when the first is due, and then again and again until it was taken.</summary>
    private void SetTimer()
    {
        if (_texts.Count == 0)
        {
            Dispose();
            return;
        }

        var soonest = _texts.Min(FindTimeLeft);
        if (soonest < TimeSpan.Zero) soonest = TimeSpan.Zero;
        _timer ??= clock.CreateTimer(_ => onTime(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _timer.Change(soonest, LongestExtra);
    }

    /// <summary>How long this one may still wait; below zero once it is due.</summary>
    private TimeSpan FindTimeLeft(HeldText held)
    {
        var news = LongestNewsWait - clock.GetElapsedTime(held.Since);
        if (held.WarnsSince is not { } since) return news;

        var warning = LongestWait - clock.GetElapsedTime(since);
        return warning < news ? warning : news;
    }

    /// <summary>
    /// How many go when those go that were due this long ago, with all before them. Some of what comes after goes too,
    /// so an answer isn't broken again for each.
    /// </summary>
    private int CountDue(TimeSpan ago)
    {
        var count = _texts.FindLastIndex(held => FindTimeLeft(held) <= -ago) + 1;
        if (count == 0) return 0;
        // With a warning goes every other one, such as what the Looking agent saw in the same photo.
        if (IsWarning(_texts[count - 1])) return _texts.FindLastIndex(IsWarning) + 1;

        // With other news goes all there is, up to a photo that the Looking agent still has to read.
        while (count < _texts.Count && !_texts[count].Text.HasMore) count++;
        return count;
    }

    private List<HeldText> Take(int count)
    {
        var taken = _texts[..count];
        _texts.RemoveRange(0, count);
        foreach (var held in taken) held.IsWaiting = false;
        SetTimer();
        return taken;
    }
}
