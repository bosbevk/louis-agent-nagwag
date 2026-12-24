namespace Nagwag.Devices.Emulators.Speech;

/// <summary>
/// A sound the pretend speaker is held in, standing for a speaker that takes a moment to fall silent: a test waits
/// until the sound is being held, then lets the speaker fall silent.
/// </summary>
public sealed class HeldSound
{
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Only the pretend speaker makes one, for its next sound.</summary>
    internal HeldSound()
    {
    }

    /// <summary>Done once a sound is being held.</summary>
    public Task Reached => _reached.Task;

    /// <summary>Lets the speaker fall silent.</summary>
    public void Release() => _released.TrySetResult();

    /// <summary>
    /// Holds the sound until a test lets go. It takes no token, since a speaker still falling silent can't be hurried.
    /// </summary>
    internal Task WaitAsync()
    {
        _reached.TrySetResult();
        return _released.Task;
    }
}
