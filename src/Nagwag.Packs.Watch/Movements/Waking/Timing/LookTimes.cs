using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Timing;

/// <summary>When each step of the look at one photo was done. It keeps nothing else of that photo.</summary>
/// <param name="photo">The photo.</param>
/// <param name="clock">The clock that the photo's own times are of.</param>
internal sealed class LookTimes(EyePhoto photo, TimeProvider clock)
{
    private readonly object _identity = photo.Identity;
    private readonly Dictionary<LookStep, DateTimeOffset> _steps = [];

    /// <summary>When the Eye says it took it.</summary>
    public DateTimeOffset? TakenAt { get; } = photo.TakenAt;

    /// <summary>When it was asked for, or taken when it came by itself.</summary>
    public DateTimeOffset? AskedAt { get; } = ReadTime(photo.AskedAt, clock);

    /// <summary>When it was here.</summary>
    public DateTimeOffset? CameAt { get; } = ReadTime(photo.CameAt, clock);

    /// <summary>Whether a step is still to come that the line about it doesn't wait for.</summary>
    public bool IsOpen => _steps.ContainsKey(LookStep.HandsPutOff) && !_steps.ContainsKey(LookStep.Hands);

    /// <summary>Whether these are of this photo.</summary>
    public bool IsOf(EyePhoto other) => ReferenceEquals(_identity, other.Identity);

    /// <summary>This step is done now.</summary>
    public void Note(LookStep step) => _steps[step] = clock.GetUtcNow();

    /// <summary>When this step was done; none when it wasn't.</summary>
    public DateTimeOffset? Find(LookStep step) => _steps.TryGetValue(step, out var at) ? at : null;

    /// <summary>A moment of the steady clock as a time.</summary>
    private static DateTimeOffset? ReadTime(long? steady, TimeProvider clock) =>
        steady is { } moment ? clock.GetUtcNow() - clock.GetElapsedTime(moment) : null;
}
