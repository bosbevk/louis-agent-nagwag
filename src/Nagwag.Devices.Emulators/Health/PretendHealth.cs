using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Emulators.Health;

/// <summary>
/// The health a pretend part answers for the parts it holds: each ok, until a test says otherwise for one of them.
/// </summary>
internal sealed class PretendHealth
{
    private readonly Lock _gate = new();
    private readonly IReadOnlyList<DevicePart> _parts;
    private readonly Dictionary<DevicePart, PartHealth> _answers;

    /// <summary>Health for these parts, each ok.</summary>
    public PretendHealth(params DevicePart[] parts)
    {
        _parts = [.. parts];
        _answers = parts.ToDictionary(part => part, PartHealth.Ok);
    }

    /// <summary>Makes one of its parts answer this from now on. A part it doesn't hold is refused.</summary>
    public void Answer(PartHealth health)
    {
        lock (_gate)
        {
            if (!_answers.ContainsKey(health.Part))
                throw new ArgumentException(null, nameof(health));

            _answers[health.Part] = health;
        }
    }

    /// <summary>The health one of its parts answers now.</summary>
    public PartHealth Of(DevicePart part)
    {
        lock (_gate)
            return _answers[part];
    }

    /// <summary>
    /// The hardware fault a real driver would report for this part when a test has set it anything but ok, naming the
    /// part and all that its health says; nothing while it is ok.
    /// </summary>
    public PartFailedException? FaultOf(DevicePart part) =>
        Of(part) is { Condition: not PartCondition.Ok, Reason: { } reason } health
            ? new PartFailedException(part, reason, beside: health.Beside)
            : null;

    /// <summary>The health of each of its parts, in the order it was given them.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckAsync(CancellationToken cancellationToken)
    {
        // A caller that has already given up gets no answer, as with every other call to a pretend part.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<IReadOnlyList<PartHealth>>(cancellationToken);

        lock (_gate)
            return Task.FromResult<IReadOnlyList<PartHealth>>([.. _parts.Select(part => _answers[part])]);
    }
}
