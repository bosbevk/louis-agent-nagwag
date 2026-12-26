namespace Nagwag.Packs.Watch.Speaking.Voices.Piper;

/// <summary>
/// One running Piper, as its voice needs it: where the words go in, where the sound and the errors come out, whether
/// and how it ended, and a way to end it.
/// </summary>
/// <remarks>
/// Humble Object. The wrapper over a real process holds no rule of its own, so every rule of the voice is tested on a
/// double, a Piper that no kill can end among them, which no real process can be made into.
/// </remarks>
internal interface IPiperChild : IDisposable
{
    /// <summary>Where the words go in. Piper speaks once this is closed.</summary>
    Stream Input { get; }

    /// <summary>The sound it makes, as bare samples.</summary>
    Stream Output { get; }

    /// <summary>What it says of itself, which may hold the words or a path.</summary>
    Stream Errors { get; }

    /// <summary>Whether it has ended.</summary>
    bool HasExited { get; }

    /// <summary>How it ended, once it has. 0 says all went well.</summary>
    int ExitCode { get; }

    /// <summary>Waits until it has ended, or the wait is called off.</summary>
    Task WaitForExitAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Ends it and all it started, at once. The wait for its end shows whether the program we started went, and not one
    /// that program started.
    /// </summary>
    void Kill();
}
