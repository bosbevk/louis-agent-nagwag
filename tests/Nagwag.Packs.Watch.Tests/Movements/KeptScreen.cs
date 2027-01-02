using System.Collections.Concurrent;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Photos.Showing.Pages;

namespace Nagwag.Packs.Watch.Tests.Movements;

/// <summary>A person's screen that keeps each photo it was handed, and answers as a test says.</summary>
internal sealed class KeptScreen : IPhotoScreen
{
    private readonly ConcurrentQueue<EyePhoto> _handed = new();
    private readonly ConcurrentQueue<(EyePhoto Photo, ReadOnlyMemory<byte> Copy)> _marked = new();
    private readonly ConcurrentQueue<OpenedPhoto> _followed = new();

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

    /// <summary>Whether it takes a copy with marks on it; it knows none until a test says so.</summary>
    public bool TakesMarks { get; set; }

    /// <summary>Every such copy it took, with its photo.</summary>
    public IReadOnlyList<(EyePhoto Photo, ReadOnlyMemory<byte> Copy)> Marked => [.. _marked];

    /// <inheritdoc />
    public Task<bool> TryShowMarkedAsync(EyePhoto photo, ReadOnlyMemory<byte> marked,
        CancellationToken cancellationToken)
    {
        if (TakesMarks) _marked.Enqueue((photo, marked));
        return Task.FromResult(TakesMarks);
    }

    /// <summary>Whether it shows several photos together; it can't until a test says so.</summary>
    public bool TakesSeveral { get; set; }

    /// <inheritdoc />
    public Task<bool> TryShowSeveralAsync(IReadOnlyList<PagePhoto> several, CancellationToken cancellationToken) =>
        Task.FromResult(TakesSeveral);

    /// <summary>What the person was told of the marks of a photo they asked for and had open.</summary>
    public IReadOnlyList<OpenedPhoto> Followed => [.. _followed];

    /// <inheritdoc />
    public void TellFollowed(OpenedPhoto opened) => _followed.Enqueue(opened);

    /// <summary>Nobody reads a photo that opened by itself, so nobody can fail to see people in it.</summary>
    public void ShowPeopleUnknown() => Assert.Fail("A photo by itself is read by nobody.");
}
