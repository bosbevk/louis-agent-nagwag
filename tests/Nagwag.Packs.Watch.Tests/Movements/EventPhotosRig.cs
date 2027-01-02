using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Logging;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Tests.Health;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;
using Nagwag.Testing.Clocks;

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

    /// <summary>The parts of an Eye with nothing real in it.</summary>
    private static readonly DevicePart[] AllPretend = [DevicePart.CameraModule, DevicePart.HeadPosition];

    private readonly ConcurrentQueue<PhotoUse> _uses = new();
    private volatile NoticedEvent? _newest;
    private int _asked;
    private int _healthReads;

    /// <summary>One that runs already, on a health read that names every part pretend.</summary>
    /// <param name="opening">What the chat opened with; the same Eye as answers now when left out.</param>
    /// <param name="limits">The limits; the program's own when left out.</param>
    /// <param name="onUse">What a test has happen besides when a use is told.</param>
    /// <param name="log">Where its lines go, in place of the log it keeps.</param>
    /// <param name="tell">Who hears each use before the log does, as in the program.</param>
    public EventPhotosRig(HealthRead? opening = null, EventPhotoLimits? limits = null, Action? onUse = null,
        ILogger? log = null, Action<PhotoUse>? tell = null)
    {
        Limits = limits ?? EventPhotoLimits.Default;
        Health = () => Task.FromResult(Healthy());
        var written = new PhotoLog(log ?? Log);
        Photos = EventPhotos.Start(TakeAsync, Screen, new PhotoLock(opening ?? Pretend, ReadHealthAsync), use =>
        {
            _uses.Enqueue(use);
            onUse?.Invoke();
            tell?.Invoke(use);
            written.Write(use);
        }, written, Limits, Clock, Newest, Came.Enqueue);
    }

    /// <summary>Each photo that was handed on for the person finder.</summary>
    public ConcurrentQueue<EyePhoto> Came { get; } = new();

    /// <summary>The newest photo of the chat, which "show it" opens.</summary>
    public NewestPhoto Newest { get; } = new();

    /// <summary>An Eye with nothing real in it, which has opened no event yet.</summary>
    public static HealthRead Pretend { get; } = HealthWith(AllPretend);

    /// <summary>The time, for the minute, the pauses between two looks and what is told.</summary>
    public DeadlineClock Clock { get; } = new(Began);

    /// <summary>The person's screen.</summary>
    public KeptScreen Screen { get; } = new();

    /// <summary>The log.</summary>
    public KeptLog<EventPhotos> Log { get; } = new();

    /// <summary>The limits it runs with.</summary>
    public EventPhotoLimits Limits { get; }

    /// <summary>What is tested.</summary>
    public EventPhotos Photos { get; }

    /// <summary>What the Eye's health is each time it is read; well, until a test says otherwise.</summary>
    public Func<Task<HealthRead>> Health { get; set; }

    /// <summary>How the camera answers when it is asked; with a photo until a test says otherwise.</summary>
    public Func<CancellationToken, Task<EyePhoto>> Camera { get; set; } = _ => Task.FromResult(APhoto);

    /// <summary>Who takes the photos with the program's own times, in place of the camera above, if anybody.</summary>
    public EyePhotographer? Photographer { get; set; }

    /// <summary>What goes wrong before the camera is asked, if anything, and whether that is after the look.</summary>
    public (PhotoFailure Why, bool AfterTheLook)? NeverAsked { get; set; }

    /// <summary>How often the camera was asked.</summary>
    public int Asked => Volatile.Read(ref _asked);

    /// <summary>How often the health was read.</summary>
    public int HealthReads => Volatile.Read(ref _healthReads);

    /// <summary>Every use of the camera that was told, in order.</summary>
    public IReadOnlyList<PhotoUse> Uses => [.. _uses];

    /// <summary>A photo as an Eye gives one.</summary>
    public static EyePhoto APhoto { get; } = new(new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }, "Taken just now.");

    /// <summary>A health that names these parts pretend.</summary>
    public static HealthRead HealthWith(IReadOnlyList<DevicePart> pretend, NoticedEvent? newest = null,
        OperatingState state = OperatingState.Watching) => HealthRead.Of(new HealthReply(state, Readiness.Ready, [],
        null, [], pretend, SwitchState.Off, newest, PiWarmth.Unread));

    /// <summary>A new event, as the Eye opens one.</summary>
    public static NoticedEvent AnEvent() =>
        new(DeviceEventId.New(), Began, [DevicePart.Radar], IsDriving: true);

    /// <summary>What the Eye says of itself now, with its newest event, in this state.</summary>
    public HealthRead Healthy(OperatingState state = OperatingState.Watching) => HealthWith(AllPretend, _newest, state);

    /// <summary>Has the Eye open an event of its own.</summary>
    public void OpenAnEvent() => _newest = AnEvent();

    /// <summary>Has the Eye forget its events, as it does when it starts again.</summary>
    public void ForgetTheEvents() => _newest = null;

    /// <summary>
    /// A movement both sensors noticed now, for which the Eye opens an event, heard at once. Gives back when it began.
    /// </summary>
    public DateTimeOffset Move()
    {
        OpenAnEvent();
        return MoveWithNoNewEvent();
    }

    /// <summary>The same movement, for which the Eye opens no event of its own.</summary>
    public DateTimeOffset MoveWithNoNewEvent()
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

    /// <summary>Waits until its log has this many lines.</summary>
    public Task UntilSaidAsync(int lines) => UntilAsync(() => Log.Lines.Count >= lines, $"Line {lines} of the log");

    /// <summary>Waits until it paused this many times to look again, so the clock can bring the next look.</summary>
    public Task UntilPausedAsync(int times) =>
        UntilAsync(() => Clock.CountSet(Limits.LookEvery) >= times, $"Pause {times} before another look");

    /// <summary>Lets every look for one movement pass, one second after the other, until there is no other.</summary>
    /// <param name="paused">How many pauses there were before it.</param>
    public async Task PassTheLooksAsync(int paused = 0)
    {
        for (var pause = 1; pause <= 3; pause++)
        {
            await UntilPausedAsync(paused + pause);
            Clock.Advance(Limits.LookEvery);
        }
    }

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => Photos.DisposeAsync();

    /// <summary>
    /// What the photographer does: it asks its guard before each ask, and asks once more when the Eye broke off.
    /// </summary>
    private async Task<EyePhoto?> TakeAsync(IAskGuard guard, CancellationToken stop)
    {
        if (Photographer is { } photographer)
            return await photographer.TakeByItselfAsync(Limits.UntilAsked, Limits.Try, guard, stop);

        if (NeverAsked is { AfterTheLook: false } early) throw new PhotoFailedException(early.Why);
        if (!await guard.MayAskAsync(stop)) return null;
        if (NeverAsked is { } late) throw new PhotoFailedException(late.Why);

        try
        {
            return await AskAsync(guard, stop);
        }
        catch (PhotoFailedException failed) when (failed.Why is PhotoFailure.CutOff)
        {
            if (!await guard.MayAskAsync(stop)) throw;
            return await AskAsync(guard, stop);
        }
    }

    /// <summary>Asks the camera once, and counts it.</summary>
    private Task<EyePhoto> AskAsync(IAskGuard guard, CancellationToken stop)
    {
        guard.NoteAsked();
        Interlocked.Increment(ref _asked);
        return Camera(stop);
    }

    /// <summary>Reads the Eye's health, and counts it.</summary>
    private Task<HealthRead> ReadHealthAsync()
    {
        Interlocked.Increment(ref _healthReads);
        return Health();
    }
}
