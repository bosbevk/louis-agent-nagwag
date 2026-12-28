using System.Collections.Concurrent;

namespace Nagwag.Devices.Service.Tests.Hosting.Qualification.LeftOut;

/// <summary>
/// Holds the start back each time it would look at how a driver's proof ended, until the test lets it, so what
/// happens in between is no race.
/// </summary>
internal sealed class HeldLooks : SynchronizationContext
{
    private readonly ConcurrentQueue<(SendOrPostCallback Look, object? State)> _held = [];

    /// <summary>How many looks are held now.</summary>
    public int Held => _held.Count;

    /// <summary>Begins this call with its looks held, and the test's own thread left as it was.</summary>
    public Task Begin(Func<Task> call)
    {
        var before = Current;
        SetSynchronizationContext(this);
        try
        {
            return call();
        }
        finally
        {
            SetSynchronizationContext(before);
        }
    }

    /// <summary>Lets every look held now go on, and what a look then waits for comes back past this.</summary>
    public void LetGo()
    {
        while (_held.TryDequeue(out var next))
            next.Look(next.State);
    }

    /// <inheritdoc />
    public override void Post(SendOrPostCallback d, object? state) => _held.Enqueue((d, state));
}
