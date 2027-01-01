using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Ranges;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Doing.Asking;

namespace Nagwag.Packs.Watch.Movements.Waking;

/// <summary>When the AI is woken for what the sensors notice, and what one of its turns may use.</summary>
/// <param name="VisitOverAfter">How long nothing is noticed before whoever comes next is a new visit.</param>
/// <param name="TurnTime">The longest one turn may take in all.</param>
/// <param name="ToolCalls">The most tools one turn may call.</param>
/// <param name="AnswerLetters">The most letters of its answer that are shown.</param>
/// <param name="PhotosKept">How many offered photos stay in memory while the chat runs, the newest ones.</param>
/// <param name="PhotoBytes">How large those may be together.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record WakeLimits(TimeSpan VisitOverAfter, TimeSpan TurnTime, int ToolCalls, int AnswerLetters,
    int PhotosKept, int PhotoBytes)
{
    /// <summary>
    /// How long it waits before it looks again after a look that came to nothing, so a fault is not tried without a
    /// rest. It is no setting, since it only protects.
    /// </summary>
    public static TimeSpan AfterAFailure { get; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long one photo may take. No person asked for it, so it keeps to what a photo that opens by itself does, but
    /// it waits for no event of the Eye.
    /// </summary>
    public EventPhotoLimits Photo { get; init; } = EventPhotoLimits.Default;

    /// <summary>How many looks one turn has at its one photo, the first of them the one that takes it.</summary>
    public int LooksInATurn { get; init; } = 4;

    /// <summary>How many people of its earlier photos are remembered.</summary>
    public PeopleLimits People { get; init; } = PeopleLimits.Default;

    /// <summary>How the AI gets the scene of a visit.</summary>
    public SceneSetup Scene { get; init; } = SceneSetup.Default;

    /// <summary>
    /// The last stretch of a turn, in which no question about its photo runs any more, so one that hangs can't keep the
    /// AI from ending with what it has. It is no setting, since it only protects that end.
    /// </summary>
    public static TimeSpan KeptForTheEnd { get; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The longest a movement's line may be held while somebody is to look after it. It is no setting: whatever the
    /// others are, the person hears of a movement within this.
    /// </summary>
    public static TimeSpan MostHeld { get; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long it waits before it tries again while the provider has no credit for it or its spending limit is
    /// reached.
    /// </summary>
    public static TimeSpan AfterNoCredit { get; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// How long after the person heard of that they hear it once more, while the same visit goes on. A new visit says
    /// it at its first try.
    /// </summary>
    public static TimeSpan NoCreditToldAgainAfter { get; } = TimeSpan.FromHours(1);

    /// <summary>
    /// How long after a look the next one may begin, while the sensors notice something and nothing new moved. None:
    /// it begins as soon as the one before has ended.
    /// </summary>
    public TimeSpan NextLookAfter { get; init; } = TimeSpan.Zero;

    /// <summary>What it may be set to.</summary>
    public static AllowedRange<TimeSpan> NextLookAfterRange { get; } = new(TimeSpan.Zero, TimeSpan.FromMinutes(10));

    /// <summary>
    /// The longest pause before a look by itself, once look after look showed nobody and nothing new, as with a sensor
    /// that is stuck on. None: it never pauses.
    /// </summary>
    public TimeSpan LongestPause { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>What that may be set to. It stays well below the shortest a visit may last.</summary>
    public static AllowedRange<TimeSpan> LongestPauseRange { get; } = new(TimeSpan.Zero, TimeSpan.FromMinutes(1));

    /// <summary>
    /// How long after the person was told why nobody could look they are told the same once more, while it goes on.
    /// </summary>
    public TimeSpan NoLookToldAgainAfter { get; init; } = TimeSpan.FromMinutes(10);

    /// <summary>What that may be set to.</summary>
    public static AllowedRange<TimeSpan> NoLookToldAgainAfterRange { get; } =
        new(TimeSpan.FromMinutes(1), TimeSpan.FromHours(1));

    /// <summary>
    /// The least time from a line of the watchman's to one that only says it still can't see, while look after look
    /// fails.
    /// </summary>
    public TimeSpan StillTryingEvery { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>What that may be set to.</summary>
    public static AllowedRange<TimeSpan> StillTryingEveryRange { get; } =
        new(TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(10));

    /// <summary>The least time from a line of the watchman's to one that only says it is still looking.</summary>
    public TimeSpan StillLookingEvery { get; init; } = TimeSpan.FromSeconds(15);

    /// <summary>What that may be set to.</summary>
    public static AllowedRange<TimeSpan> StillLookingEveryRange { get; } =
        new(TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(10));

    /// <summary>How long nobody has to come back before the person hears that it is quiet again.</summary>
    public TimeSpan QuietAgainAfter { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// How long the AI's words may take before the program tells by itself what has to be told. None: it tells that at
    /// once, and the AI is asked for no more than what it can add.
    /// </summary>
    public TimeSpan WordsWithin { get; init; } = TimeSpan.Zero;

    /// <summary>What that may be set to. Any longer, and somebody who came is old news.</summary>
    public static AllowedRange<TimeSpan> WordsWithinRange { get; } = new(TimeSpan.Zero, TimeSpan.FromSeconds(30));

    /// <summary>
    /// How long the photos of its looks may go to the reader at a smaller size before one goes out as it was taken,
    /// since somebody small or far may be missed in the others.
    /// </summary>
    public TimeSpan FullLookEvery { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>What that may be set to.</summary>
    public static AllowedRange<TimeSpan> FullLookEveryRange { get; } =
        new(TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(5));

    /// <summary>
    /// How often the Eye takes a photo while the sensors notice something, also while a model reads one or answers.
    /// None: each look takes its own once the one before has ended, and nobody looks while the AI answers.
    /// </summary>
    public TimeSpan PhotoEvery { get; init; } = TimeSpan.Zero;

    /// <summary>Whether an optional look at the visit's previous photos may add an action observation.</summary>
    public bool ReadVisitActions { get; init; }

    /// <summary>
    /// Whether the Eye takes a photo every half second while its sensors notice something, read three seconds at a time
    /// beside the ordinary looks. An Eye that doesn't allow it is looked at with single photos.
    /// </summary>
    public bool FastPhotos { get; init; }

    /// <summary>
    /// How many photos go to the model whole to say what somebody does, spread evenly and with the newest among them.
    /// </summary>
    public int? PacketPhotos { get; init; }

    /// <summary>
    /// How they go, every time. With a film strip each set is one strip, whatever the person finder makes of it; none
    /// leaves it to <see cref="PacketPhotos"/>.
    /// </summary>
    public DoingWay? PacketWay { get; init; }

    /// <summary>
    /// The way a packet's photos go: the one a person set, else one by one where they set a number of photos, and else
    /// as a collage.
    /// </summary>
    internal DoingWay WayOfAPacket => PacketWay ?? (PacketPhotos is null ? DoingWay.Collage : DoingWay.Separate);

    /// <summary>What that may be set to.</summary>
    public static AllowedRange<int> PacketPhotosRange { get; } = new(1, 6);

    /// <summary>The most tokens the model may answer to that; none leaves it at the usual.</summary>
    public int? PacketAnswerTokens { get; init; }

    /// <summary>What that may be set to. With less, what somebody does wouldn't fit in the form.</summary>
    public static AllowedRange<int> PacketAnswerTokensRange { get; } = new(80, 1000);

    /// <summary>
    /// Whether the packets that waited are still read once a movement's photos are over, the newest first. It is for a
    /// model on the person's own computer, which costs nothing and falls behind; else only the newest is.
    /// </summary>
    public bool ReadsEveryPacket { get; init; }

    /// <summary>How many packets of the fast photos the model reads at once, the newest first.</summary>
    public int PacketsAtOnce { get; init; } = 1;

    /// <summary>What that may be set to.</summary>
    public static AllowedRange<int> PacketsAtOnceRange { get; } = new(1, 4);

    /// <summary>What that may be set to. How often its camera may take one, the Eye itself decides.</summary>
    public static AllowedRange<TimeSpan> PhotoEveryRange { get; } = new(TimeSpan.Zero, TimeSpan.FromMinutes(1));

    /// <summary>
    /// How long after a step the very same one of the same person wakes the AI again. None: it does so each time, so
    /// whoever walks up and down is told of each time.
    /// </summary>
    public TimeSpan SameStepAgainAfter { get; init; } = TimeSpan.Zero;

    /// <summary>What that may be set to.</summary>
    public static AllowedRange<TimeSpan> SameStepAgainAfterRange { get; } =
        new(TimeSpan.Zero, TimeSpan.FromMinutes(10));

    /// <summary>What the program warns the person of at once.</summary>
    public AtOnceList AtOnce { get; init; } = AtOnceList.Default;

    /// <summary>
    /// How much of a visit is remembered, with what a person set for a step made again and for the warnings.
    /// </summary>
    internal RoomLimits ForARoom(TimeProvider clock) => RoomLimits.Default with
    {
        SameStepAgainAfter = SameStepAgainAfter,
        AtOnce = AtOnce with { Zone = clock.LocalTimeZone }
    };

    /// <summary>
    /// How long after a question about one person's hands the next may be asked, while somebody is there. None: hands
    /// are never asked about by themselves. It needs a place for the person, from the person finder or the reader.
    /// </summary>
    public TimeSpan HandsEvery { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>What that may be set to.</summary>
    public static AllowedRange<TimeSpan> HandsEveryRange { get; } = new(TimeSpan.Zero, TimeSpan.FromMinutes(10));

    /// <summary>
    /// How hard a model thinks for a look the program begins and for the turn of the AI it wakes. Nobody waits for the
    /// thinking of a watchman, so that is not at all unless a person sets it.
    /// </summary>
    public ReasoningEffort Thinking { get; init; } = ReasoningEffort.None;

    /// <summary>
    /// The limits a program runs with. A person may make a turn's time longer for a slow model. It has more calls than
    /// its looks and its end need, since a call that is refused costs no look.
    /// </summary>
    public static WakeLimits Default { get; } = new(
        VisitOverAfter: TimeSpan.FromMinutes(10),
        TurnTime: TimeSpan.FromMinutes(1),
        ToolCalls: 10,
        AnswerLetters: 600,
        PhotosKept: 50,
        PhotoBytes: 128 * 1024 * 1024);

    /// <summary>Shorter, and who sits still is many visits; longer, and the next person is no new one.</summary>
    public static AllowedRange<TimeSpan> VisitOverAfterRange { get; } =
        new(TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(30));

    /// <summary>
    /// The shortest a visit may last with this long until its next look: a minute longer, since a visit that is over
    /// first never has that look.
    /// </summary>
    public static TimeSpan LeastVisitFor(TimeSpan nextLookAfter) =>
        nextLookAfter > TimeSpan.Zero ? nextLookAfter + TimeSpan.FromMinutes(1) : VisitOverAfterRange.Least;

    /// <summary>
    /// Shorter, and a photo that is read in the usual time comes too late. The most is for a slow model on a person's
    /// own computer.
    /// </summary>
    public static AllowedRange<TimeSpan> TurnTimeRange { get; } =
        new(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(3));

    /// <summary>
    /// With fewer than two it can't look and end its turn. The most leaves room for refused calls beside every look.
    /// </summary>
    public static AllowedRange<int> ToolCallsRange { get; } = new(2, 14);

    /// <summary>The bounds of the looks one turn has at its photo.</summary>
    public static AllowedRange<int> LooksInATurnRange { get; } = new(1, 7);

    /// <summary>
    /// What each look after the first adds to the least time a turn has to have. It is an estimate that wasn't
    /// measured, with the AI's own request after the look counted in.
    /// </summary>
    private static TimeSpan LaterLook { get; } = TimeSpan.FromSeconds(5);

    /// <summary>The fewest calls a turn with this many looks has to have: each of them, and its end.</summary>
    public static int LeastCallsFor(int looks) => ToolCallsRange.Least + looks - 1;

    /// <summary>
    /// The shortest a turn with this many looks may be. The least of all is the usual time for its picture and
    /// <see cref="KeptForTheEnd"/>, so a longer time for the picture makes it as much longer.
    /// </summary>
    /// <param name="looks">How many looks it has.</param>
    /// <param name="onePicture">How long the reader may take over its picture.</param>
    public static TimeSpan LeastTimeFor(int looks, TimeSpan onePicture)
    {
        var longer = onePicture - ReadingLimits.Default.OnePicture;
        return TurnTimeRange.Least + (longer > TimeSpan.Zero ? longer : TimeSpan.Zero) + (looks - 1) * LaterLook;
    }

    /// <summary>
    /// The most looks that fit a turn with these calls and this time, up to the default. The time for the list of
    /// people and the places counts here alone, so it takes a look away before it stops a start that a person's own
    /// looks fitted.
    /// </summary>
    public static int MostLooksFor(int calls, TimeSpan time, bool givesPlaces, TimeSpan onePicture)
    {
        var added = ReadingLimits.TimeForPeople + (givesPlaces ? ReadingLimits.TimeForPlaces : TimeSpan.Zero);
        var looks = Default.LooksInATurn;
        while (looks > LooksInATurnRange.Least &&
               (LeastCallsFor(looks) > calls || LeastTimeFor(looks, onePicture) + added > time))
            looks--;
        return looks;
    }

    /// <summary>
    /// The bounds of how much of an answer is shown. With less, who is there and what they do wouldn't fit.
    /// </summary>
    public static AllowedRange<int> AnswerLettersRange { get; } = new(240, 600);

    /// <summary>
    /// The most letters kept of an answer the person read only a part of, for the AI they ask about it. It is no
    /// setting, since it only bounds what that AI is sent.
    /// </summary>
    public static int MostLettersKept => 2000;

    /// <summary>The bounds of how many photos are kept: the last one, up to a whole night of them.</summary>
    public static AllowedRange<int> PhotosKeptRange { get; } = new(1, 200);

    /// <summary>The bounds of their size together, from a few large photos to half a gigabyte.</summary>
    public static AllowedRange<int> PhotoBytesRange { get; } = new(16 * 1024 * 1024, 512 * 1024 * 1024);
}
