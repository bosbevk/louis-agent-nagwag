using LouisAgent.Abstractions.Packs;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Hearing;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Logging;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Told.Asking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Closer;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Sharing;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Sources;

namespace Nagwag.Packs.Watch;

/// <summary>
/// Nagwag's own tools for an agent, a toolset for each kind of thing they do, so a program names only those it wants.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md">the framework's ADR 0027: engine, identities and packs</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0028-packs-stay-convertible-to-mcp.md">the framework's ADR 0028: packs stay convertible to MCP</seealso>
public sealed class WatchPack : IAgentPack
{
    /// <summary>What an identity names the pack by.</summary>
    public const string PackName = "watch";

    /// <summary>The toolset that takes a photo and shows it to the person.</summary>
    public const string Photos = "photos";

    /// <summary>The toolset that says what the camera sees. Unlike a shown photo, that one goes to a model.</summary>
    public const string View = "view";

    /// <summary>The toolset that says how the Eye is.</summary>
    public const string Health = "health";

    /// <summary>
    /// The toolset that opens the photo of something the watchman told. It is the chat's AI's alone, and it is empty
    /// where nothing is ever woken.
    /// </summary>
    public const string Told = "told";

    /// <summary>The toolset the AI that is woken for a movement ends its turn with.</summary>
    public const string Ending = "ending";

    /// <summary>The toolset it looks with. There is none while no picture may go to a model.</summary>
    public const string Looking = "looking";

    /// <summary>The tool every turn the AI is woken for ends with, by the name it knows it by.</summary>
    public const string EndingTool = nameof(EndingTools.Conclude);

    /// <summary>The tool it looks with, by that name.</summary>
    public const string LookingTool = nameof(LookTools.LookNow);

    /// <summary>The tool it looks closer at one place of that picture with, by that name.</summary>
    public const string CloserTool = nameof(LookCloserTools.LookCloser);

    /// <summary>The guide that tells an agent its Eye can't turn.</summary>
    private const string CantTurnGuide = "eye-that-cant-turn";

    /// <summary>The guide that tells an agent it is the watchman who told what stands in the chat.</summary>
    private const string ToldGuide = "told-photos";

    /// <summary>The same guide where it can't look by itself, such as when no picture may go to a model.</summary>
    private const string ToldGuideWithNoWatch = "told-photos-no-watch";

    /// <summary>
    /// The prompts built into this pack, one source for the whole process: once the framework has read a process's
    /// prompts, it refuses a source it hasn't seen.
    /// </summary>
    private static readonly IFileProvider SharedPrompts = EmbeddedPrompts.Of(typeof(WatchPack).Assembly);

    private readonly Uri? _eye;
    private readonly EyePhotographer _photographer;
    private readonly IPhotoScreen _screen;
    private readonly EyeHealthLimits _healthLimits;
    private readonly WakeLimits _waking;

    /// <summary>The turn of the AI that is woken for a movement, which its own tools write in.</summary>
    private readonly AwakeTurn _turn = new();

    /// <summary>Everybody who was given a number since the chat opened.</summary>
    private readonly PeopleInThisChat _people;

    /// <summary>Opens every photo the person asks to see, so it knows which of them is the last.</summary>
    private readonly PhotoOpener _opener;
    private readonly PassedPhotos _passed;

    /// <summary>Makes what reads a photo, for the tools and the watch; none while none may go to a model.</summary>
    private readonly Func<PictureReader?> _makeReader;
    private readonly Func<Exception, ModelRefusal>? _refusalOf;

    /// <summary>What looks after a movement, asked from a tool's own thread; none until the listening began.</summary>
    private volatile AwakeWatch? _watch;

    /// <summary>The tools for this Eye.</summary>
    /// <param name="eye">Where the Eye answers, or none when the settings name no Eye.</param>
    /// <param name="limits">How large a photo may be and how long it may take.</param>
    /// <param name="screen">Where the person sees a photo.</param>
    /// <param name="readingModel">
    /// Gives the model that reads a photo, asked for once the tools are made; none while no photo may go to a model.
    /// </param>
    /// <param name="readingLimits">How long reading a photo may take, how much is sent and how much answered.</param>
    /// <param name="healthLimits">How long the Eye may take to give its health and how much it may answer.</param>
    /// <param name="tryTakeReading">
    /// Asked right before each picture whether one may be read now, which uses up what it allows. How many that is, and
    /// for what, is the program's own rule.
    /// </param>
    /// <param name="hasNoMotors">Whether the Eye can't turn, which the agent is then told.</param>
    /// <param name="waking">When the AI is woken for a movement, and what one of its turns may use.</param>
    /// <param name="wakes">Whether it ever is. Left out it isn't, and its tools aren't here at all.</param>
    /// <param name="isMissing">Whether the settings say the Eye has no such part. Left out it has every part.</param>
    /// <param name="watches">
    /// Whether the program can look by itself, as its first line says; whether it does is asked of its watch each time.
    /// Left out it can't.
    /// </param>
    /// <param name="sight">Whether the model sees pictures. Left out it does.</param>
    /// <param name="findMessage">
    /// Which message of the person's is being answered, so one message opens each photo once; none when nobody says.
    /// </param>
    /// <param name="refusalOf">
    /// What tells why the model's provider turned a request down; left out, nothing does.
    /// </param>
    public WatchPack(Uri? eye, PhotoLimits limits, IPhotoScreen screen, Func<IChatClient>? readingModel,
        ReadingLimits readingLimits, EyeHealthLimits healthLimits, Func<bool> tryTakeReading, bool hasNoMotors,
        WakeLimits waking, bool wakes = false, Func<DevicePart, bool>? isMissing = null,
        bool watches = false, PictureSight sight = PictureSight.Yes, Func<string?>? findMessage = null,
        Func<Exception, ModelRefusal>? refusalOf = null)
    {
        (_eye, _screen, _healthLimits, _waking, _refusalOf) = (eye, screen, healthLimits, waking, refusalOf);
        var photographer = _photographer = new EyePhotographer(eye, limits);
        _people = new PeopleInThisChat(waking.People);
        _opener = new PhotoOpener(screen);
        AwakeToolsets = !wakes ? [] : readingModel is null ? [Ending] : [Ending, Looking];
        _passed = new PassedPhotos(_opener.Newest) { OverAfter = waking.VisitOverAfter };
        _makeReader = () => PictureReader.For(readingModel, readingLimits, sight, refusalOf);
        var asked = new AskedPhotoTools(photographer, screen, tryTakeReading, _people, sight, _opener)
        { MakeReader = _makeReader, MakeCheck = CheckWith };
        PackToolset[] all =
        [
            new PackToolset(Photos, "Takes a photo with the Eye and shows it to the person",
                Skill: hasNoMotors ? CantTurnGuide : null, MissingSettings: _ => [],
                CreateTools: _ =>
                    [asked.MakeShowing(wakes && readingModel is not null && sight != PictureSight.No)],
                ToolTypes: [typeof(PhotoTools)]),
            new PackToolset(View, "Takes a photo with the Eye, shows it to the person and says what it shows",
                Skill: null, MissingSettings: _ => [],
                CreateTools: _ => [asked.MakeDescribing()],
                ToolTypes: [typeof(ViewTools)]),
            new PackToolset(Health, "Says how the Eye is", Skill: null, MissingSettings: _ => [],
                CreateTools: _ => [new HealthTools(eye, healthLimits, isMissing ?? (_ => false),
                    () => watches && _watch is { } watch ? watch.Condition : WatchCondition.Off)],
                ToolTypes: [typeof(HealthTools)]),
            new PackToolset(Told, "Opens, or reads again, the photo of something the watchman told the person",
                Skill: (wakes, watches) switch
                {
                    (false, _) => null,
                    (_, true) => ToldGuide,
                    _ => ToldGuideWithNoWatch
                }, MissingSettings: _ => [],
                CreateTools: _ => !wakes ? [] : AskToldPhotoTools.MakeSet(Notes, findMessage, _makeReader(),
                    tryTakeReading, sight, _opener, isChecked: Spotter is not null),
                ToolTypes: wakes ? [typeof(ToldPhotoTools), typeof(AskToldPhotoTools)] : []),
            new PackToolset(Ending, "Ends a turn the AI was woken for", Skill: null, MissingSettings: _ => [],
                CreateTools: _ => [new EndingTools(_turn)], ToolTypes: [typeof(EndingTools)]),
            new PackToolset(Looking, "Takes a photo nobody asked for and says what it shows", Skill: null,
                MissingSettings: _ => [],
                CreateTools: _ =>
                {
                    var reader = _makeReader()!;
                    return
                    [
                        new LookTools(_turn, photographer, reader, waking.Photo, _people, NoteRead)
                            { Passed = _passed, Check = CheckWith(reader) },
                        new LookCloserTools(_turn, reader, recordTestRead: NoteRead) { IsChecked = Spotter is not null }
                    ];
                },
                ToolTypes: [typeof(LookTools), typeof(LookCloserTools)])
        ];
        // The framework puts every toolset there is before its first model, so one that isn't wanted isn't there.
        Toolsets = [.. all.Where(set => set.Name is not (Ending or Looking) || AwakeToolsets.Contains(set.Name))];
    }

    /// <summary>Where the Eye's words of a refused photo go, since no person and no AI reads them.</summary>
    public void Report(ILogger log) => _photographer.Log = log;

    /// <summary>Where the person explicitly asked the host to record evidence of watch reads in this chat.</summary>
    public Action<WatchPhotoRead>? RecordTestRead { get; init; }

    /// <summary>What finds people before a model looks, where photos may go to one. The program lets it go.</summary>
    public FittedSpotter? Spotter { get; init => field = SharedSpotter.Of(value); }

    /// <summary>What keeps the photos the watch looks at and those a person asks for; none keeps none.</summary>
    public IPhotoKeeper? PhotoKeeper { init => _passed.KeepWith(value, _photographer); }

    /// <summary>The photos a program opens by itself when the person plainly asks for one.</summary>
    public PhotosAtHand AtHand => new(_opener, () => Notes.Photos, AwakeToolsets.Contains(Looking));

    /// <inheritdoc />
    public string Name => PackName;

    /// <summary>What the watchman told the person in this chat.</summary>
    public WatchNotes Notes { get; } = new(TimeProvider.System);

    /// <summary>
    /// The toolsets that only the AI that is woken may have. They look and end its turn, and do nothing else.
    /// </summary>
    public IReadOnlyList<string> AwakeToolsets { get; }

    /// <inheritdoc />
    public IReadOnlyList<PackToolset> Toolsets { get; }

    /// <inheritdoc />
    public IFileProvider Prompts => SharedPrompts;

    /// <inheritdoc />
    public IReadOnlyList<string> Requires => [];

    /// <summary>
    /// Starts listening to this Eye's two sensors and, where the program wants that, opens a photo by itself for a
    /// movement both of them noticed. Those are taken in turn with the tools' own, and no AI hears of them.
    /// </summary>
    /// <param name="opening">The read of the Eye's health the program opened with, which says what Eye this is.</param>
    /// <param name="opensPhotos">Whether a photo may open by itself at all.</param>
    /// <param name="photos">How often one may, and how long it may take.</param>
    /// <param name="log">Where the notices and the photos are written down.</param>
    /// <param name="tell">
    /// Gets the news in all of it, one at a time and before the log does, with the listening's own end and another Eye
    /// among it. The next ask of the Eye waits for it, so it must be quick. A fault in it costs that news alone.
    /// </param>
    /// <param name="listened">The sensors the Eye has, which alone are listened to.</param>
    /// <param name="awake">
    /// Whom the AI is woken through, where the pack was made with limits for that; none when it isn't. Then no photo
    /// opens by itself, since the AI looks at the same movements.
    /// </param>
    /// <param name="withdraw">
    /// Takes the movements of a stretch of time out of what of <paramref name="tell"/>'s news still waits to be said,
    /// once the person has read of them; none where nothing waits.
    /// </param>
    public EventListening StartListening(HealthRead opening, bool opensPhotos, EventPhotoLimits photos, ILogger log,
        Action<News> tell, NoticingSensors listened = NoticingSensors.MotionSensor | NoticingSensors.Radar,
        IAwakeHost? awake = null, Action<DateTimeOffset, DateTimeOffset>? withdraw = null)
    {
        // With the AI woken, a movement's line waits for what that comes to.
        var lines = new MovementLines(tell, TimeProvider.System, withdraw);
        return StartListening(opening, opensPhotos, photos, log, listened,
            sensors => [new NewsHearer(new NewsSource(sensors, TimeProvider.System), lines.Tell)], awake, lines);
    }

    /// <summary>The same, with whoever hears all of it before a photo is thought of and before the log.</summary>
    /// <param name="opening">The read of the Eye's health the program opened with.</param>
    /// <param name="opensPhotos">Whether a photo may open by itself at all.</param>
    /// <param name="photos">How often one may, and how long it may take.</param>
    /// <param name="log">Where the notices and the photos are written down.</param>
    /// <param name="listened">The sensors the Eye has, which alone are listened to.</param>
    /// <param name="makeHearers">
    /// Makes them for the sensors that are listened to. It is given those here, so the two never differ.
    /// </param>
    /// <param name="awake">Whom the AI is woken through; none when it isn't.</param>
    /// <param name="lines">The sensors' own news on its way to the person, which the waking may hold back.</param>
    internal EventListening StartListening(HealthRead opening, bool opensPhotos, EventPhotoLimits photos, ILogger log,
        NoticingSensors listened, Func<NoticingSensors, IReadOnlyList<IEventHearer>> makeHearers,
        IAwakeHost? awake = null, MovementLines? lines = null)
    {
        var waking = awake is null
            ? null
            : StartWaking(opening, listened, log, awake,
                lines ?? new MovementLines(_ => { }, TimeProvider.System));
        // The AI hears each notice last, so the person has the sensor's own line first.
        var heard = new HeardEvents(waking is null ? makeHearers(listened) : [.. makeHearers(listened), waking], log);
        var byItself = opensPhotos && waking is null ? StartPhotos(opening, photos, log, heard) : null;
        var listening = LoggedListening.Start(_eye, log, notice =>
        {
            heard.Hear(notice);
            byItself?.Hear(notice);
        }, listened, heard.HearTheEnd, now =>
        {
            lines?.Hear(now);
            waking?.Hear(now);
        });
        return new EventListening(listening, byItself, heard.HearAnotherEye, waking,
            waking is null ? lines : null);
    }

    /// <summary>The local input for opted-in desktop simulations with a pretend camera.</summary>
    internal DesktopPacketInput? PacketInput { get; init; }

    /// <summary>Starts waiting for movements the AI is woken for.</summary>
    private AwakeWatch StartWaking(HealthRead opening, NoticingSensors fitted, ILogger log, IAwakeHost host,
        MovementLines lines) =>
        _watch = new AwakeWatch(MakeParts(opening, log, host, lines), _waking, fitted, TimeProvider.System);

    /// <summary>Hands on what the Looking agent read, to the keeper and to a test's record.</summary>
    private void NoteRead(WatchPhotoRead read)
    {
        _passed.NoteRead(read);
        RecordTestRead?.Invoke(read);
    }

    /// <summary>What the waking works with in this program.</summary>
    internal AwakeParts MakeParts(HealthRead opening, ILogger log, IAwakeHost host, MovementLines lines)
    {
        // Without its tools there is nothing to wake.
        if (AwakeToolsets.Count == 0) throw new InvalidOperationException();
        var offered = new OfferedPhotos(_waking, _screen, _opener);
        // Its turns are counted, so its lock lets it look again at somebody whose event had a photo.
        var parts = new AwakeParts(host, _turn, LockFor(opening, opensByItself: false), offered,
            CanLook: AwakeToolsets.Contains(Looking), new AwakeLog(log), lines, _people, RefusalOf: _refusalOf)
            .WithSpotter(Spotter, PacketInput, _waking)
            .WithReaders(_makeReader(), _photographer, _waking, NoteRead, _passed);
        (Notes.Photos, Notes.Story) = (offered, () => parts.Story?.Newest);
        return parts;
    }

    /// <summary>What holds the people in a tool's photo against the finder; none without a finder or reader.</summary>
    private AskedPhotoCheck? CheckWith(PictureReader? reader) => reader is not null && Spotter is { } finder
        ? new AskedPhotoCheck(finder, reader, () => _photographer.Log, TimeProvider.System)
        : null;

    /// <summary>What a photo that nobody asked for goes through.</summary>
    private PhotoLock LockFor(HealthRead opening, bool opensByItself) =>
        new(opening, () => EyeHealthReader.ReadAsync(_eye, _healthLimits), opensByItself);

    /// <summary>Starts waiting for movements that a photo opens for.</summary>
    private EventPhotos StartPhotos(HealthRead opening, EventPhotoLimits photos, ILogger log, HeardEvents heard)
    {
        var written = new PhotoLog(log);
        return EventPhotos.Start(
            (guard, stop) => _photographer.TakeByItselfAsync(photos.UntilAsked, photos.Try, guard, stop),
            _screen, LockFor(opening, opensByItself: true), use =>
            {
                heard.Hear(use);
                written.Write(use);
            }, written, photos, TimeProvider.System, _opener.Newest);
    }
}
