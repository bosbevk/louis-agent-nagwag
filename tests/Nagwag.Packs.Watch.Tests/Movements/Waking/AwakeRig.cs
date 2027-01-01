using System.Collections.Concurrent;
using System.Net;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using Nagwag.Packs.Watch.Telling.Sources;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking;

/// <summary>
/// The waking with nothing real around it: a clock the test moves, an Eye whose events the test opens, and a script in
/// the model's place, which works the turn as its tools would.
/// </summary>
internal sealed class AwakeRig : IAwakeHost, IAsyncDisposable
{
    /// <summary>Both sensors.</summary>
    public const NoticingSensors Both = NoticingSensors.MotionSensor | NoticingSensors.Radar;

    /// <summary>How long a test waits in real time for what should come at once.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly ConcurrentQueue<WakeCall> _calls = new();
    private readonly ConcurrentQueue<AwakeNews> _told = new();
    private readonly ConcurrentQueue<HelperFinding> _findings = new();
    private readonly ConcurrentQueue<NewsOrigin> _origins = new();
    private readonly ConcurrentQueue<News> _shown = new();
    private readonly ConcurrentQueue<OpenedPhoto> _followed = new();
    private readonly ConcurrentQueue<SignOfLife> _signs = new();
    private readonly IReadOnlyList<DevicePart> _pretend;

    private readonly ConcurrentQueue<(DateTimeOffset From, DateTimeOffset Until)> _withdrawn = new();

    /// <summary>What cuts off the turn that the model at work was woken for.</summary>
    private readonly AsyncLocal<CancellationToken> _asked = new();

    private int _turnsCounted;

    /// <summary>One that waits for movements already.</summary>
    /// <param name="visitIsTold">
    /// Whether the sensors have noticed something all along, so the visit's first line is behind them and each movement
    /// here is a later one of it.
    /// </param>
    /// <param name="first">Makes what gives the first word about a new visit; left out, nothing does.</param>
    /// <param name="story">Makes what looks without the AI, before the first; left out, the AI looks by itself.</param>
    /// <param name="stream">Makes the Eye's queue of photos every half second; left out, the Eye has none.</param>
    public AwakeRig(WakeLimits? limits = null, NoticingSensors fitted = Both, bool canLook = true,
        HealthRead? opening = null, bool visitIsTold = true, Func<AwakeRig, FirstLook>? first = null,
        Func<AwakeRig, StoryLook>? story = null, DesktopPacketInput? packetInput = null,
        Func<AwakeRig, StreamSource>? stream = null)
    {
        Limits = limits ?? WakeLimits.Default;
        Passed = new PassedPhotos(Newest);
        Health = opening ?? EventPhotosRig.Pretend;
        _pretend = Health.Health?.PretendParts ?? [];
        Offered = new OfferedPhotos(Limits, Screen);
        Hold = new PhotoLock(Health, ReadHealthAsync, opensByItself: false);
        Lines = new MovementLines(_shown.Enqueue, Clock, (from, until) => _withdrawn.Enqueue((from, until)));
        if (visitIsTold)
        {
            Lines.Tell(new News(EyeNews.MotionNoticed, Clock.GetUtcNow() - TimeSpan.FromMinutes(1)));
            _shown.Clear();
        }

        var looks = story?.Invoke(this);
        var parts = Parts = new AwakeParts(this, Turn, Hold, Offered, canLook, Written, Lines,
            People, first?.Invoke(this), RefusalOf, looks)
        {
            PacketInput = packetInput,
            Stream = stream?.Invoke(this),
            PacketTurns = PacketTurns = new ReadingTurns(Limits.PacketsAtOnce),
            Passed = Passed
        };
        Watch = new AwakeWatch(parts, Limits, fitted, Clock);
        Model = SeeAsync;
    }

    /// <summary>Where the sensors' own news goes on its way to the person.</summary>
    public MovementLines Lines { get; }

    /// <summary>What the waking works with.</summary>
    public AwakeParts Parts { get; }

    /// <summary>The news of the sensors the person was shown.</summary>
    public IReadOnlyList<News> Shown => [.. _shown];

    /// <summary>The stretches of time whose waiting lines were taken back, since the person read of them.</summary>
    public IReadOnlyList<(DateTimeOffset From, DateTimeOffset Until)> Withdrawn => [.. _withdrawn];

    /// <summary>What looks at the Eye before each photo.</summary>
    public PhotoLock Hold { get; }

    /// <summary>The time.</summary>
    public DeadlineClock Clock { get; } = new(EventPhotosRig.Began);

    /// <summary>The limits it runs with.</summary>
    public WakeLimits Limits { get; }

    /// <summary>What the Eye says of itself now.</summary>
    public HealthRead Health { get; set; }

    /// <summary>The turn the script works in.</summary>
    public AwakeTurn Turn { get; } = new();

    /// <summary>Who waits to have a packet of the stream read.</summary>
    public ReadingTurns PacketTurns { get; }

    /// <summary>Who was given a number; nobody, until a test has a look name them.</summary>
    public PeopleInThisChat People { get; } = new(PeopleLimits.Default);

    /// <summary>The person's screen.</summary>
    public KeptScreen Screen { get; } = new();

    /// <summary>What each photo goes through on its way to a reader.</summary>
    public PassedPhotos Passed { get; }

    /// <summary>The newest photo a reader was given.</summary>
    public NewestPhoto Newest { get; } = new();

    /// <summary>The photos they were offered.</summary>
    public OfferedPhotos Offered { get; }

    /// <summary>The log.</summary>
    public KeptLog<AwakeWatch> Log { get; } = new();

    /// <summary>What writes in it, one for the whole watch as in the program.</summary>
    public AwakeLog Written => field ??= new AwakeLog(Log);

    /// <summary>What is tested.</summary>
    public AwakeWatch Watch { get; }

    /// <summary>What the model does when it is woken; it looks and tells until a test says otherwise.</summary>
    public Func<WakeCall, CancellationToken, Task> Model { get; set; }

    /// <summary>
    /// What the Eye waits for before it says how it is, which a look asks first; nothing until a test holds it back.
    /// </summary>
    public Func<Task> BeforeTheEyeAnswers { get; set; } = () => Task.CompletedTask;

    /// <summary>What the model was woken with, each time.</summary>
    public IReadOnlyList<WakeCall> Calls => [.. _calls];

    /// <summary>What the person was told, in order.</summary>
    public IReadOnlyList<AwakeNews> Told => [.. _told];

    /// <inheritdoc />
    public async Task WakeAsync(WakeCall call, CancellationToken cancellationToken)
    {
        _calls.Enqueue(call);
        _asked.Value = cancellationToken;
        // No real model answers on its caller's thread. Here that may be the test's own, in the middle of moving the
        // clock, and look after look would follow there without end.
        await Task.Yield();
        await Model(call, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>What the Eye says of itself, once it answers.</summary>
    private async Task<HealthRead> ReadHealthAsync()
    {
        await BeforeTheEyeAnswers();
        return Health;
    }

    /// <inheritdoc />
    public void Tell(AwakeNews news, NewsOrigin origin)
    {
        _origins.Enqueue(origin);
        _told.Enqueue(news);
    }

    /// <summary>The words that came too late to be shown, in order.</summary>
    public ConcurrentQueue<AwakeNews> KeptAside { get; } = new();

    /// <inheritdoc />
    public void KeepAside(AwakeNews news, EyePhoto photo) => KeptAside.Enqueue(news);

    /// <summary>What each helper found, in order.</summary>
    public IReadOnlyList<HelperFinding> Findings => [.. _findings];

    /// <inheritdoc cref="IAwakeHost.TellFinding" />
    public void TellFinding(HelperFinding finding) => _findings.Enqueue(finding);

    /// <summary>What each of those was about, in order.</summary>
    public IReadOnlyList<NewsOrigin> Origins => [.. _origins];

    /// <summary>Each time they were told of the marks of a photo that was open already.</summary>
    public IReadOnlyList<OpenedPhoto> Followed => [.. _followed];

    /// <inheritdoc />
    public void TellMarked(OpenedPhoto opened) => _followed.Enqueue(opened);

    /// <summary>The short lines that said the watching goes on, in order.</summary>
    public IReadOnlyList<SignOfLife> Signs => [.. _signs];

    /// <inheritdoc />
    public void TellSign(SignOfLife sign) => _signs.Enqueue(sign);

    /// <summary>Why the person was told that the watch goes on with single photos, each time.</summary>
    public ConcurrentQueue<StreamTrouble> Singles { get; } = new();

    /// <inheritdoc />
    public void TellSingles(StreamTrouble why) => Singles.Enqueue(why);

    /// <summary>What the person was told of lost photos, in order.</summary>
    public ConcurrentQueue<PhotoLoss> Lost { get; } = new();

    /// <inheritdoc />
    public void TellLost(PhotoLoss loss) => Lost.Enqueue(loss);

    /// <summary>Tells a provider's refusal by the status alone, as a test scripts it.</summary>
    public static ModelRefusal RefusalOf(Exception failure) => failure switch
    {
        HttpRequestException { StatusCode: HttpStatusCode.PaymentRequired } => ModelRefusal.CreditUsedUp,
        HttpRequestException { StatusCode: HttpStatusCode.BadRequest } => ModelRefusal.BadRequest,
        OperationCanceledException => ModelRefusal.NotRefused,
        _ => ModelRefusal.Other
    };

    /// <summary>How many turns the host was told of, each of which it counts the cost of.</summary>
    public int TurnsCounted => Volatile.Read(ref _turnsCounted);

    /// <inheritdoc />
    public void BeginTurn() => Interlocked.Increment(ref _turnsCounted);

    /// <summary>Has these sensors notice something now, for which the Eye opens an event of its own.</summary>
    public DateTimeOffset Move(NoticingSensors by = Both)
    {
        // The same parts as at the opening, or it would be another Eye.
        Health = EventPhotosRig.HealthWith(_pretend, EventPhotosRig.AnEvent(), OperatingState.Detection);
        return MoveWithNoNewEvent(by);
    }

    /// <summary>The same, in the event the Eye has already.</summary>
    public DateTimeOffset MoveWithNoNewEvent(NoticingSensors by = Both)
    {
        var now = Clock.GetUtcNow();
        var kind = by switch
        {
            NoticingSensors.MotionSensor => EyeNews.MotionNoticed,
            NoticingSensors.Radar => EyeNews.RadarNoticed,
            _ => EyeNews.BothNoticed
        };
        // As the listening hands it on: the sensors' news first, then the waking.
        Lines.Tell(new News(kind, now));
        Watch.Hear(new Notice.Movement(now, by));
        return now;
    }

    /// <summary>Lets this many minutes pass, and has something move at their end.</summary>
    public DateTimeOffset MoveAfter(int minutes)
    {
        Clock.Advance(TimeSpan.FromMinutes(minutes));
        return Move();
    }

    /// <summary>
    /// Lets this much time pass, but none while a turn is at work, or a slow computer would use that turn's time up.
    /// The limits need a turn's time that no other wait has.
    /// </summary>
    public void PassBetweenTurns(TimeSpan time)
    {
        if (!Clock.Runs(Limits.TurnTime)) Clock.Advance(time);
    }

    /// <summary>
    /// A turn that takes its photo, has it read and says this. The reader sees one person until a test says otherwise.
    /// </summary>
    public async Task SayAsync(string words, Finding finding = Finding.SomethingNew,
        PeopleSeen people = PeopleSeen.One, bool writing = false)
    {
        var photo = Turn.TakePhoto(CancellationToken.None);
        HoldsUnlessCutOff(photo is not null, "the turn has a photo");
        HoldsUnlessCutOff(await photo!.MayAskAsync(CancellationToken.None), "the lock lets it through");
        photo.NoteAsked();
        Turn.NoteSeen(EventPhotosRig.APhoto, new PictureReading([], [], people, writing), CancellationToken.None);
        HoldsUnlessCutOff(Turn.TryConclude(finding, words, CancellationToken.None), "the end of the turn is taken");
    }

    /// <summary>
    /// A turn that is over, as when a test lets its rig go, takes nothing more. The model stops there, as a real one.
    /// </summary>
    private void HoldsUnlessCutOff(bool holds, string what)
    {
        if (!holds) _asked.Value.ThrowIfCancellationRequested();
        Assert.That(holds, Is.True, what);
    }

    /// <summary>Has each later turn find nothing worth telling in a photo that shows these people.</summary>
    public void FindNothingNew(PeopleSeen people, bool writing = false) =>
        Model = (_, _) => SayAsync("", Finding.NothingNew, people, writing);

    /// <summary>Lets this many seconds pass, and has something move at their end.</summary>
    public DateTimeOffset MoveAfterSeconds(int seconds, NoticingSensors by = Both)
    {
        Clock.Advance(TimeSpan.FromSeconds(seconds));
        return Move(by);
    }

    /// <summary>
    /// Waits until the wait for a look this far off is set. The clock moved before that, it would be counted from the
    /// new time.
    /// </summary>
    public Task UntilLookIsSetAsync(int seconds) => UntilAsync(
        () => Clock.CountSet(TimeSpan.FromSeconds(seconds)) > 0, $"The wait of {seconds} s for the next look");

    /// <summary>Waits until the model was woken this many times and each turn's end is in the log.</summary>
    public Task UntilWokenAsync(int times) =>
        UntilAsync(() => _calls.Count >= times && Log.Lines.Count(line => IsAnEnd(line.Text)) >= times,
            $"Turn {times}");

    /// <summary>
    /// Whether a line says how a turn ended. A turn writes others before its end, as why somebody has their number.
    /// </summary>
    private static bool IsAnEnd(string line) =>
        line.StartsWith("Nobody looked at", StringComparison.Ordinal) ||
        (line.StartsWith("The AI was woken for", StringComparison.Ordinal) &&
         !line.Contains("the first look was turned down", StringComparison.Ordinal));

    /// <summary>Waits until the person was told this many things.</summary>
    public Task UntilToldAsync(int times) => UntilAsync(() => _told.Count >= times, $"Line {times}");

    /// <summary>Waits until this holds, and fails naming it when it never does.</summary>
    public async Task UntilAsync(Func<bool> holds, string what)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (over.IsCancellationRequested)
                Assert.Fail($"{what} never came. Told: {string.Join(", ", Told)}. Log: {string.Join(", ", Log.Lines)}");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => Watch.DisposeAsync();

    /// <summary>The usual turn.</summary>
    private Task SeeAsync(WakeCall call, CancellationToken stop) => SayAsync("A man sits at the desk.");
}
