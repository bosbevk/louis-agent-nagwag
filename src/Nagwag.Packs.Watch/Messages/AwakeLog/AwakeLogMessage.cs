using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Bursts;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Looks;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Rows;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Sets;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Timing;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Verdicts;

namespace Nagwag.Packs.Watch.Messages.AwakeLog;

/// <summary>
/// What the log keeps of each time the AI was woken, or should have been. No line holds its words, a photo's or the
/// Eye's.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum AwakeLogMessage
{
    [Description("The AI was woken for the movement of {MovementAtUtc}: {Outcome}.")]
    [Holes(typeof(AwakeHoles))]
    Woken,

    [Description("Nobody looked at the movement of {MovementAtUtc} ({Outcome}).")]
    [Holes(typeof(AwakeHoles))]
    NotSeen,

    [Description("The AI's turn for the movement of {MovementAtUtc} was lost to a fault ({Fault}).")]
    [Holes(typeof(AwakeFaultHoles))]
    Fault,

    [Description("A closer look at the photo for the movement of {MovementAtUtc} couldn't be cut ({Fault}).")]
    [Holes(typeof(AwakeFaultHoles))]
    CutFailed,

    [Description("Not all of the reading for the movement of {MovementAtUtc} could be used ({Fault}).")]
    [Holes(typeof(AwakeFaultHoles))]
    FormWrong,

    [Description("In the photo of {PhotoAtUtc}, number {Number}: {Why}.")]
    [Holes(typeof(NumberHoles))]
    Number,

    [Description("In the photo of {PhotoAtUtc}, no number: {Why}.")]
    [Holes(typeof(WaitingHoles))]
    NoNumber,

    [Description("In the photo of {PhotoAtUtc}, person {Number}: {Spot}, {Posture}. New: {News}.")]
    [Holes(typeof(PersonSeenHoles))]
    PersonSeen,

    [Description("In the photo of {PhotoAtUtc}, new beside whoever is in it: {News}.")]
    [Holes(typeof(BesideThemHoles))]
    BesideThem,

    [Description("Before the photo of {PhotoAtUtc} the Eye took {Skipped} that no model read.")]
    [Holes(typeof(SkippedHoles))]
    Skipped,

    [Description("The photos of the visit before this one were let go, {Unread} of them read by no model.")]
    [Holes(typeof(UnreadHoles))]
    LetGoUnread,

    [Description("The burst of stills after the photo of {PhotoAtUtc} ended: {Outcome}. Stills taken: {Stills}. " +
                 "Of its packets read: {Read}, failed: {Failed}, dropped: {Dropped}, missed: {Missed}. " +
                 "Stills the detector didn't judge: {NotLooked}, of them by a failure: {DetectorFailures}.")]
    [Holes(typeof(PacketBurstHoles))]
    PacketBurst,

    [Description("With the burst after the photo of {PhotoAtUtc}, photos that came in: {Came}, looked at by the " +
                 "person finder: {Looked}, not looked at: {NotLooked}. The most that waited for it at once: " +
                 "{Longest}. Seconds from the last photo until none waited: {EmptyAfter}.")]
    [Holes(typeof(FinderCountHoles))]
    FinderCount,

    [Description("At the end, photos that came in after the last burst or with none: {Came}, looked at by the " +
                 "person finder: {Looked}, not looked at: {NotLooked}. The most that waited for it at once: " +
                 "{Longest}. Seconds from the last photo until none waited: {EmptyAfter}.")]
    [Holes(typeof(FinderRestHoles))]
    FinderRest,

    [Description("some still wait")] StillWaiting,

    [Description("Only the row of waiting photos found somebody in the photo of {PhotoAtUtc}: people {People}, " +
                 "animals {Animals}. That was {Seconds} seconds after it came in.")]
    [Holes(typeof(OnlyInTheRowHoles))]
    OnlyInTheRow,

    [Description("The person finder and the photo of {PhotoAtUtc}: waited {Waited} s, took {Took} s, {Outcome}. " +
                 "Stopped and done again: {Stopped}. Animals that are part of the view: {PartOfView}.")]
    [Holes(typeof(RowLookHoles))]
    RowLook,

    [Description("a time the Eye didn't say")] NoTime,

    [Description("looked at")] LookedAt,

    [Description("not looked at")] NotLookedAt,

    [Description("The set of photos up to {PhotoAtUtc} went to the Looking agent as {Way}. {Outcome} in " +
                 "{Milliseconds} ms.")]
    [Holes(typeof(PhotoSetHoles))]
    PhotoSet,

    [Description("one strip, {Rows}")]
    [Holes(typeof(OneStripHoles))]
    OneStrip,

    [Description("one strip, no close-up ({Why}), {Rows}")]
    [Holes(typeof(StripAloneHoles))]
    StripAlone,

    [Description("{Rows} rows of {Columns}")]
    [Holes(typeof(StripRowsHoles))]
    StripRows,

    [Description("one row")] OneRow,

    [Description("one collage")] OneCollage,

    [Description("{Count} pictures (no strip was made of them)")]
    [Holes(typeof(SinglePicturesHoles))]
    SinglePictures,

    [Description("the person finder saw nobody")] FinderSawNobody,

    [Description("no close-up came in time")] NoCloseUp,

    [Description("the person finder failed")] FinderFailed,

    [Description("there is no person finder")] NoFinder,

    [Description("somebody was found and none was cut")] NoneCut,

    [Description("It was read")] SetRead,

    [Description("It gave no answer")] SetUnread,

    [Description("Who is in the photo of {PhotoAtUtc}: {Verdict}. The person finder says {Finder}, the model " +
                 "{Model}. Seen by only one of them beside that: {Maybes}. Close-ups sent: {CloseUps}. " +
                 "Photos with something too faint or cut off for a box: {TooFaint}.")]
    [Holes(typeof(PhotoJudgedHoles))]
    PhotoJudged,

    [Description("The full description of the photo of {PhotoAtUtc} counts {Counted} people and lists {Listed}, so " +
                 "its own count is left out.")]
    [Holes(typeof(CountLeftOutHoles))]
    CountLeftOut,

    [Description("no verdict")] NoVerdict,

    [Description("In the burst after the photo of {PhotoAtUtc} the Eye had no photo at {Missing} places ({Why}), and " +
                 "{LeftOut} photos went to no model since newer ones came.")]
    [Holes(typeof(PhotosLostHoles))]
    PhotosLost,

    [Description("With the burst after the photo of {PhotoAtUtc}, {Passed} numbers of the Eye's queue were passed " +
                 "over, from before it began, after quiet, or while the camera opened.")]
    [Holes(typeof(PassedOverHoles))]
    PassedOver,

    [Description("Of the event of {EventAtUtc} the photos lost were {Photos} ({Why}), the last at {AtUtc}.")]
    [Holes(typeof(LostHoles))]
    Lost,

    [Description("Of the event of {EventAtUtc} photos may be lost that nobody can count, {Photos} of them known " +
                 "({Why}), at {AtUtc}.")]
    [Holes(typeof(LostHoles))]
    MayBeLost,

    [Description("no reason")] NoReason,

    [Description("From {MovementAtUtc} the watch goes on with single photos: {Outcome}.")]
    [Holes(typeof(AwakeHoles))]
    Singles,

    [Description("The first line of the visit of {SensorAtUtc} came {Line} ms after the sensor. Of its photo, in ms " +
                 "after the sensor: asked for {Asked}, here {Here}, person finder {Finder}, count {Count}, story " +
                 "{Story}, hands {Hands}.")]
    [Holes(typeof(FirstLineHoles))]
    FirstLine,

    [Description("One read of the Eye's queue: {Photos} photos, {Bytes} bytes, {Milliseconds} ms. Age of the newest: " +
                 "{Newest}. The camera was {Camera} when it moved.")]
    [Holes(typeof(QueueReadHoles))]
    QueueRead,

    [Description("open")] CameraOpen,

    [Description("closed")] CameraClosed,

    [Description("{Milliseconds} ms")]
    [Holes(typeof(SilenceHoles))]
    NewestAge,

    [Description("none came")] NoneCame,

    [Description("not done")] NotDone,

    [Description("nothing")] NoNews,

    [Description("no number")] Unnumbered,

    [Description("{News} again")]
    [Holes(typeof(AgainHoles))]
    Again,

    [Description("In the photo of {PhotoAtUtc} not everybody is listed with a place (people counted: {Counted}, " +
                 "listed: {Listed}, boxed: {Boxed}).")]
    [Holes(typeof(PeopleCountedHoles))]
    PeopleShort,

    [Description("""
        Another Eye answers now, so the listening stopped. This chat notices nothing more, so open it again.
        """)]
    AnotherEye,

    [Description("it told the person")] Told,

    [Description("nothing new")] NothingNew,

    [Description("nothing new, so the program told of the people in the photo")]
    ToldByTheProgram,

    [Description("nothing new, so the sensors' line was shown")]
    NothingNewButLine,

    [Description("it never ended its turn, so the program went by the people in the photo")]
    NeverEnded,

    [Description("the program told what happened, in its own words")]
    ToldSteps,

    [Description("its words came after something newer, so they were kept with the event and not shown")]
    KeptAside,

    [Description("quiet was asked for meanwhile, so nothing was told")]
    Quiet,

    [Description("the first look was turned down with no thinking, so it gets the least there is from now on")]
    FirstThinks,

    [Description("The person got a short line at {MovementAtUtc}: {Outcome}.")]
    [Holes(typeof(AwakeHoles))]
    Sign,

    [Description("A visit ended. The longest the person saw no line while a sensor noticed something was " +
                 "{Milliseconds} ms.")]
    [Holes(typeof(SilenceHoles))]
    LongestSilence,

    [Description("still looking")] StillLooking,

    [Description("still can't see")] StillCannotSee,

    [Description("the sensors are quiet")] SensorsQuiet,

    [Description("somebody is still there")] StillThere,

    [Description("it is quiet again")] QuietAgain
}
