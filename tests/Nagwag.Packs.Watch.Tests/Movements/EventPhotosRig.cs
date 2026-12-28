using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Logging;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Tests.Health;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Movements;

/// <summary>
/// The photos by themselves with nothing real around them: a clock the test moves, an Eye that answers what the test
/// says, and a screen that keeps what it was handed.
/// </summary>
internal sealed class EventPhotosRig : IAsyncDisposable
{
    /// <summary>When every test begins, by the computer's own clock.</summary>
    public static readonly DateTimeOffset Began = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);

    /// <summary>How long a test waits in real time for what should come at once.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly ConcurrentQueue<PhotoUse> _uses = new();
    private int _asked;
    private int _healthReads;

    /// <summary>One that runs already, on a health read that names every part pretend.</summary>
    /// <param name="opening">What the chat opened with; the same Eye as answers now when left out.</param>
    /// <param name="limits">The limits; the program's own when left out.</param>
    /// <param name="onUse">What a test has happen besides when a use is told.</param>
    /// <param name="log">Where its lines go, in place of the log it keeps.</param>
    public EventPhotosRig(HealthRead? opening = null, EventPhotoLimits? limits = null, Action? onUse = null,
        ILogger? log = null)
    {
        Limits = limits ?? EventPhotoLimits.Default;
        Photos = EventPhotos.Start(TakeAsync, Screen, new PhotoLock(opening ?? Pretend, ReadHealthAsync), use =>
        {
            _uses.Enqueue(use);
            onUse?.Invoke();
        }, new PhotoLog(log ?? Log), Limits, Clock);
    }

    /// <summary>An Eye with nothing real in it.</summary>
    public static HealthRead Pretend { get; } = HealthWith([DevicePart.CameraModule, DevicePart.HeadPosition]);

    /// <summary>The time, for the minute and for what is told.</summary>
    public FakeTimeProvider Clock { get; } = new(Began);

    /// <summary>The person's screen.</summary>
    public KeptScreen Screen { get; } = new();

    /// <summary>The log.</summary>
    public KeptLog<EventPhotos> Log { get; } = new();

    /// <summary>The limits it runs with.</summary>
    public EventPhotoLimits Limits { get; }

    /// <summary>What is tested.</summary>
    public EventPhotos Photos { get; }

    /// <summary>What the Eye's health is each time it is read.</summary>
    public Func<Task<HealthRead>> Health { get; set; } = () => Task.FromResult(Pretend);

    /// <summary>How the camera answers when it is asked; with a photo until a test says otherwise.</summary>
    public Func<CancellationToken, Task<EyePhoto>> Camera { get; set; } = _ => Task.FromResult(APhoto);

    /// <summary>Whether its time is over before its turn at the camera comes.</summary>
    public bool TurnNeverComes { get; set; }

    /// <summary>How often the camera was asked.</summary>
    public int Asked => Volatile.Read(ref _asked);

    /// <summary>How often the health was read.</summary>
    public int HealthReads => Volatile.Read(ref _healthReads);

    /// <summary>Every use of the camera that was told, in order.</summary>
    public IReadOnlyList<PhotoUse> Uses => [.. _uses];

    /// <summary>A photo as an Eye gives one.</summary>
    public static EyePhoto APhoto { get; } = new(new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }, "Taken just now.");

    /// <summary>A health that names these parts pretend.</summary>
    public static HealthRead HealthWith(IReadOnlyList<DevicePart> pretend) => HealthRead.Of(new HealthReply(
        OperatingState.Watching, Readiness.Ready, [], null, [], pretend, SwitchState.Off, null, PiWarmth.Unread));

    /// <summary>A movement both sensors noticed now, heard at once. Gives back when it began.</summary>
    public DateTimeOffset Move()
    {
        var now = Clock.GetUtcNow();
        Photos.Hear(new Notice.Movement(now, NoticingSensors.MotionSensor | NoticingSensors.Radar));
        return now;
    }

    /// <summary>Waits until this holds, and fails naming it when it never does.</summary>
    public async Task UntilAsync(Func<bool> holds, string what)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (over.IsCancellationRequested)
                Assert.Fail($"{what} never came. Used: {string.Join(", ", Uses)}. Log: {string.Join(", ", Log.Lines)}");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>Waits until the camera's use was told this many times, and its line is written.</summary>
    public Task UntilUsedAsync(int times) => UntilAsync(() => Uses.Count >= times, $"The use of photo {times}");

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => Photos.DisposeAsync();

    /// <summary>What the Eye would do: asked how it is first, and then for a photo.</summary>
    private async Task<EyePhoto?> TakeAsync(Func<CancellationToken, Task<bool>> mayTake, CancellationToken stop)
    {
        if (TurnNeverComes) throw new PhotoFailedException(PhotoFailure.TimedOut);
        if (!await mayTake(stop)) return null;

        Interlocked.Increment(ref _asked);
        return await Camera(stop);
    }

    /// <summary>Reads the Eye's health, and counts it.</summary>
    private Task<HealthRead> ReadHealthAsync()
    {
        Interlocked.Increment(ref _healthReads);
        return Health();
    }
}
