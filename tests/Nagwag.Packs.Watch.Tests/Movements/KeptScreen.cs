using System.Collections.Concurrent;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Packs.Watch.Tests.Movements;

/// <summary>A person's screen that keeps each photo it was handed, and answers as a test says.</summary>
internal sealed class KeptScreen : IPhotoScreen
{
    private readonly ConcurrentQueue<EyePhoto> _handed = new();

    /// <summary>Every photo it was handed, in order, whether or not it took it.</summary>
    public IReadOnlyList<EyePhoto> Handed => [.. _handed];

    /// <summary>Why no photo can be shown here; none until a test says so.</summary>
    public string? Reason { get; set; }

    /// <summary>What it does with a photo; it takes each one until a test says otherwise.</summary>
    public Func<CancellationToken, Task<string?>> Shows { get; set; } = _ => Task.FromResult<string?>(null);

    /// <inheritdoc />
    public string? WhyNot() => Reason;

    /// <inheritdoc />
    public Task<string?> ShowAsync(EyePhoto photo, CancellationToken cancellationToken)
    {
        _handed.Enqueue(photo);
        return Shows(cancellationToken);
    }

    /// <summary>Nobody reads a photo that opened by itself, so nobody can fail to see people in it.</summary>
    public void ShowPeopleUnknown() => Assert.Fail("A photo by itself is read by nobody.");
}
