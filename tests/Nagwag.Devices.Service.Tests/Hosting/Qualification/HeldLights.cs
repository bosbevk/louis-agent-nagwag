using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;

namespace Nagwag.Devices.Service.Tests.Hosting.Qualification;

/// <summary>
/// Lights whose qualification waits for the test and never honours its token, as a hung driver wouldn't, so a test can
/// see the start walk away at its deadline; and which keep, in order, what was asked of them.
/// </summary>
internal sealed class HeldLights : IInfraredLights, IQualifies
{
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _qualificationBegan =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly Lock _gate = new();
    private readonly List<string> _asked = [];

    /// <summary>Lights that qualify at once, when the test doesn't hold them.</summary>
    public HeldLights(bool held = true)
    {
        if (!held)
            _released.SetResult();
    }

    /// <summary>What was asked of the lights, in order: "qualify", "qualified", "on", "inhibit", "stop".</summary>
    public IReadOnlyList<string> Asked
    {
        get
        {
            lock (_gate)
                return [.. _asked];
        }
    }

    /// <summary>
    /// Ends once the lights were asked to qualify, so a test can move the clock only after an attempt the start
    /// begins on a thread of its own has really begun.
    /// </summary>
    public Task QualificationBegan => _qualificationBegan.Task;

    /// <summary>The token the last qualification was given.</summary>
    public CancellationToken QualificationToken { get; private set; }

    /// <summary>What the qualification throws once released, a part's fault or anything else, if given.</summary>
    public Exception? Fault { get; init; }

    /// <summary>What the qualification does as its token is cancelled, though it runs on, if given.</summary>
    public Action? OnCallOff { get; init; }

    /// <summary>Lets a held qualification end.</summary>
    public void Release() => _released.TrySetResult();

    /// <summary>Whether a held qualification blocks its caller's thread, as a driver stuck in a read would.</summary>
    public bool BlocksItsThread { get; init; }

    /// <summary>Waits for the test, never for its token, then qualifies or throws the fault.</summary>
    public Task QualifyAsync(CancellationToken cancellationToken)
    {
        QualificationToken = cancellationToken;
        if (OnCallOff is { } answer)
            cancellationToken.Register(answer);
        Note("qualify");
        _qualificationBegan.TrySetResult();

        // A blocking driver gives nothing back to its caller until the test releases it.
        if (BlocksItsThread)
            _released.Task.GetAwaiter().GetResult();
        return FinishQualifyingAsync();
    }

    /// <summary>Waits for the test, then qualifies or throws the fault.</summary>
    private async Task FinishQualifyingAsync()
    {
        await _released.Task;
        if (Fault is { } fault)
            throw fault;
        Note("qualified");
    }

    /// <summary>Whether the inhibit throws, as a bus that didn't answer, once it is noted.</summary>
    public bool InhibitFails { get; init; }

    /// <summary>
    /// What the inhibit waits for once it is noted, blocking its caller's thread, as a call stuck in the kernel would.
    /// </summary>
    public Task? InhibitHeldUntil { get; init; }

    /// <summary>Notes the inhibit, waits when the test holds it, then throws when the test says it fails.</summary>
    public void AssertInhibit()
    {
        Note("inhibit");
        InhibitHeldUntil?.GetAwaiter().GetResult();
        if (InhibitFails)
            throw new IOException("the inhibit's own bus");
    }

    /// <summary>Whether a health check hangs, never honouring its token.</summary>
    public bool CheckHangs { get; init; }

    /// <summary>Ok, whenever asked, or never, when the test says the check hangs.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        CheckHangs
            ? new TaskCompletionSource<IReadOnlyList<PartHealth>>().Task
            : Task.FromResult<IReadOnlyList<PartHealth>>([PartHealth.Ok(DevicePart.InfraredLights)]);

    /// <summary>Notes that light was asked for, and gives none.</summary>
    public Task TurnOnAsync(CancellationToken cancellationToken)
    {
        Note("on");
        return Task.CompletedTask;
    }

    /// <summary>Not asked in these tests.</summary>
    public Task TurnOffAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <summary>Not asked in these tests.</summary>
    public Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    /// <summary>Not asked in these tests.</summary>
    public LightsSample ReadLatest() => throw new NotSupportedException();

    /// <summary>Whether the stop hangs, never honouring its token.</summary>
    public bool StopHangs { get; init; }

    /// <summary>A stop the test scripts, in place of one that ends at once.</summary>
    public IStops? ScriptedAs { get; init; }

    /// <summary>Notes the stop, then runs the test's own, ends, or hangs when the test says so.</summary>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        Note("stop");
        if (ScriptedAs is { } scripted)
            return scripted.StopAsync(cancellationToken);
        return StopHangs ? new TaskCompletionSource().Task : Task.CompletedTask;
    }

    /// <summary>Keeps what was asked.</summary>
    private void Note(string asked)
    {
        lock (_gate)
            _asked.Add(asked);
    }
}
