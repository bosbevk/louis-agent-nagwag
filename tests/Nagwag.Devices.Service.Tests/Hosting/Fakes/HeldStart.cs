using Microsoft.Extensions.Hosting;

namespace Nagwag.Devices.Service.Tests.Hosting.Fakes;

/// <summary>
/// Work inside the service that holds its start at the very end, once the server already serves and before the service
/// checks its addresses, until the test lets it go.
/// </summary>
public sealed class HeldStart : IHostedLifecycleService
{
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Finishes once the start is held, with the server serving.</summary>
    public Task Reached => _reached.Task;

    /// <summary>Lets the start go on.</summary>
    public void Release() => _released.TrySetResult();

    /// <summary>Nothing to do before the services start.</summary>
    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Nothing to do as the services start.</summary>
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Every service has started, the server too, so the start is held here until the test lets it go.
    /// </summary>
    public Task StartedAsync(CancellationToken cancellationToken)
    {
        _reached.TrySetResult();
        return _released.Task.WaitAsync(cancellationToken);
    }

    /// <summary>Nothing to do before the services stop.</summary>
    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Nothing to do as the services stop.</summary>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Nothing to do once the services have stopped.</summary>
    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
