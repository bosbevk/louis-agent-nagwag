using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Tests.Opening;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Asking;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Telling.Sources;
using Nagwag.Testing.Clocks;

namespace Nagwag.Bench.Cli.Tests.Telling.Played;

/// <summary>
/// An evening's sensors, photos and answers, played through the watch's and the chat's own code. No line of it is
/// written by a test, and the Manager is a script that has nothing to add.
/// </summary>
internal sealed class PlayedEvening : IAwakeHost, IAsyncDisposable
{
    private const NoticingSensors Both = NoticingSensors.MotionSensor | NoticingSensors.Radar;

    /// <summary>How long a test waits in real time for work that should end by itself.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly WorkUnderWay _work = new();
    private readonly DeadlineClock _clock;
    private readonly PlayedEye _eye;
    private readonly IReadOnlyList<DateTimeOffset> _marks;
    private readonly ToldLinesRig _chat;
    private readonly AwakeHost _host;
    private readonly AwakeTurn _turn = new();
    private readonly MovementLines _lines;
    private readonly NewsSource _news;
    private readonly AwakeWatch _watch;
    private DateTimeOffset _movedAt;

    /// <summary>One that begins at this time of the evening, with these photos to come.</summary>
    public PlayedEvening(string begins, params PlayedPhoto[] photos) : this(begins, _ => null, photos)
    {
    }

    /// <summary>The same, with what keeps its photos.</summary>
    public PlayedEvening(string begins, Func<TimeProvider, IPhotoKeeper?> makeKeeper, params PlayedPhoto[] photos)
    {
        var day = new DateTimeOffset(2027, 1, 10, 0, 0, 0, TimeSpan.Zero);
        _clock = new DeadlineClock(day + TimeSpan.Parse(begins));
        _eye = new PlayedEye(photos, day, _clock);
        _marks = [.. photos.SelectMany(one => (string[])[one.Taken, one.Counted, one.Read]).Select(_eye.At).Order()];
        // These three have loops of their own, and all that goes on later goes on in one of them.
        Keeper = _work.Start(() => makeKeeper(_clock));
        _chat = _work.Start(() => new ToldLinesRig(clock: _clock, awaitsPhotos: true));
        _host = new AwakeHost(null!, _chat.Told.Say, _chat.Told.SayBeside, _chat.Told.SayPassing, _clock,
            new WatchNotes(_clock) { Keeper = Keeper });
        _lines = new MovementLines(_chat.Told.Tell, _clock, _chat.Told.Withdraw);
        _news = new NewsSource(Both, _clock);
        _watch = _work.Start(() => new AwakeWatch(FitParts(), WakeLimits.Default, Both, _clock));
    }

    /// <summary>The evening's time.</summary>
    public TimeProvider Clock => _clock;

    /// <summary>How long this computer works on each photo and answer, while the evening's time stands still.</summary>
    public TimeSpan WorksFor { init => _eye.WorksFor = value; }

    /// <summary>What keeps its photos; none keeps none.</summary>
    private IPhotoKeeper? Keeper { get; }

    /// <summary>What the person reads.</summary>
    public PretendScreen Screen => _chat.Screen;

    /// <summary>At this time a sensor notices something.</summary>
    public async Task MoveAsync(string time, NoticingSensors by = NoticingSensors.MotionSensor)
    {
        await PassUntilAsync(time);
        Hear(SensorsNow.Notices);
        _movedAt = _clock.GetUtcNow();
        Hear(new Notice.Movement(_movedAt, by));
        await SettleAsync();
    }

    /// <summary>At this time the other sensor notices the same movement.</summary>
    public async Task JoinAsync(string time, NoticingSensors by)
    {
        await PassUntilAsync(time);
        Hear(new Notice.Joined(_movedAt, by));
        await SettleAsync();
    }

    /// <summary>At this time no sensor notices anything any more.</summary>
    public async Task QuietAsync(string time)
    {
        await PassUntilAsync(time);
        Hear(SensorsNow.Nothing);
        await SettleAsync();
    }

    /// <summary>
    /// Lets the evening go on until then. It stops at each photo and answer, so all that follows from one is done
    /// before the next.
    /// </summary>
    public async Task PassUntilAsync(string time)
    {
        var end = _eye.At(time);
        await SettleAsync();
        while (_clock.GetUtcNow() is var now && now < end)
        {
            var next = new[] { end, now.AddSeconds(5) }.Concat(_marks.Where(mark => mark > now)).Min();
            _clock.Advance(next - now);
            await SettleAsync();
        }
    }

    /// <inheritdoc />
    public void BeginTurn() { }

    /// <inheritdoc />
    public Task WakeAsync(WakeCall call, CancellationToken cancellationToken)
    {
        _turn.TryConclude(Finding.NothingNew, "", cancellationToken);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Tell(AwakeNews news, NewsOrigin origin) => _host.Tell(news, origin);

    /// <inheritdoc />
    public void TellFinding(HelperFinding finding) => _host.TellFinding(finding);

    /// <inheritdoc />
    public void TellMarked(OpenedPhoto opened) => _host.TellMarked(opened);

    /// <inheritdoc />
    public void TellSign(SignOfLife sign) => _host.TellSign(sign);

    /// <summary>Lets the watch go and then the chat, as the program does.</summary>
    public async ValueTask DisposeAsync()
    {
        await _watch.DisposeAsync();
        await _chat.DisposeAsync();
    }

    /// <summary>The program's own parts round the pretend camera, finder and model.</summary>
    private AwakeParts FitParts()
    {
        var (limits, log) = (WakeLimits.Default, new AwakeLog(NullLogger.Instance));
        var health = HealthRead.Of(new HealthReply(OperatingState.Watching, Readiness.Ready, [], null, [],
            [DevicePart.CameraModule], SwitchState.Off, null, PiWarmth.Unread));
        var offered = new OfferedPhotos(limits, new NoScreen());
        var people = new PeopleInThisChat(limits.People);
        var photographer = new EyePhotographer(_ => Task.FromResult<IPhotoLine>(_eye), PhotoLimits.Default, _clock);
        var passed = new PassedPhotos(clock: _clock) { OverAfter = limits.VisitOverAfter };
        passed.KeepWith(Keeper, photographer);
        var reader = new PictureReader(_eye, ReadingLimits.Default, _clock, PictureSight.Yes);
        var book = new StillBook(_eye.Finder, new LocalTracker(new TrackLimits(), _clock));
        var judge = new PhotoJudge(book, SpotLimits.Default, log, _clock);
        passed.Finder = judge.Photos;
        var story = new StoryLook(_turn, photographer, reader, limits, people, _clock, offered.Has)
        {
            Judge = judge,
            Found = TellFinding,
            RecordTestRead = passed.NoteRead,
            Passed = passed
        };
        var hold = new PhotoLock(health, () => Task.FromResult(health), opensByItself: false, _clock);
        return new AwakeParts(this, _turn, hold, offered, CanLook: true, log, _lines, people, Story: story)
        {
            Judge = judge,
            Passed = passed
        };
    }

    /// <summary>As the listening hands it on: the sensors' own news first, then the waking.</summary>
    private void Hear(Notice notice)
    {
        foreach (var news in _news.Hear(notice)) _lines.Tell(news);
        _watch.Hear(notice);
    }

    private void Hear(SensorsNow now)
    {
        _lines.Hear(now);
        _watch.Hear(now);
    }

    /// <summary>
    /// Waits until nothing of the evening is at work any more, however long that takes, so its clock never runs on past
    /// an answer. Work on its way to another thread or to the disk has none, so it also has to be still for a moment.
    /// </summary>
    private async Task SettleAsync()
    {
        var (last, since, began) = ((-1, ""), Stopwatch.GetTimestamp(), Stopwatch.GetTimestamp());
        while (Stopwatch.GetElapsedTime(since) < TimeSpan.FromMilliseconds(40))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5)).ConfigureAwait(false);
            Assert.That(Stopwatch.GetElapsedTime(began), Is.LessThan(Patience), "The evening's work never ends.");
            var now = (_eye.Steps, Screen.Draw(80));
            if (now == last && !_work.IsGoingOn) continue;
            (last, since) = (now, Stopwatch.GetTimestamp());
        }
    }

    /// <summary>Nobody opens a photo here.</summary>
    private sealed class NoScreen : IPhotoScreen
    {
        public string? WhyNot() => null;

        public Task<string?> ShowAsync(EyePhoto photo, CancellationToken cancellationToken) =>
            Task.FromResult<string?>(null);

        public void ShowPeopleUnknown() { }
    }
}
