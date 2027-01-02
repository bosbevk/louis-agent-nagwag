using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Coming;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Reading;

namespace Nagwag.Bench.Cli.Messages.Keeping.Events;

/// <summary>The lines in which a kept event is told to the AI the person talks to.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum EventWordsText
{
    [Description("""
{Name}: until {Until}, photos {Photos}, read {Read}, lost {Lost}, most people on one photo {People}.
""")]
    [Holes(typeof(ShortlyHoles))]
    Shortly,

    [Description("Everybody who came, {Count} by what was read: {People}.")]
    [Holes(typeof(EverybodyHoles))]
    Everybody,

    [Description("{Who}, seen from {From} to {To}")]
    [Holes(typeof(CameHoles))]
    Came,

    [Description("At {At} {Who}.")]
    [Holes(typeof(CameAtHoles))]
    CameAt,

    [Description("{Who} in {Clothes}")]
    [Holes(typeof(ClothedHoles))]
    Clothed,

    [Description("maybe {Words}")]
    [Holes(typeof(JustWordsHoles))]
    MaybeOne,

    [Description("a {Words}")]
    [Holes(typeof(JustWordsHoles))]
    OneOfThem,

    [Description("an {Words}")]
    [Holes(typeof(JustWordsHoles))]
    OneBeforeVowel,

    [Description("{Count} more")]
    [Holes(typeof(HowManyMoreHoles))]
    CameMore,

    [Description("nobody that I saw")] CameNobody,

    [Description("somebody")] CameSomebody,

    [Description("something, and I can't tell what")]
    CameUnknown,

    [Description("The newest: {Events} Before those came {More} more.")]
    [Holes(typeof(NewestHoles))]
    Newest,

    [Description("I couldn't read {Count} more.")]
    [Holes(typeof(HowManyMoreHoles))]
    MoreUnreadable,

    [Description("At {At}: {Words}")]
    [Holes(typeof(AtThatTimeHoles))]
    AtThatTime,

    [Description("Began at {At}, noticed by {Sensors}. Photos kept: {Photos}. Read by {Looking}, told by {Manager}.")]
    [Holes(typeof(BeganHoles))]
    Began,

    [Description("""
This is an older event. What the person was told, whether photos were lost, and clothes, hands and places weren't kept.
""")]
    Older,

    [Description("Photos lost: {Photos}, because of: {Why}, the last at {At}.")]
    [Holes(typeof(LostHoles))]
    Lost,

    [Description("The person was told ({Photo}): {Line}")]
    [Holes(typeof(ToldThenHoles))]
    Told,

    [Description("They read only that. All that was seen: {Words}")]
    [Holes(typeof(JustWordsHoles))]
    InFull,

    [Description("What RF-DETR found on the photos wasn't kept.")]
    NothingLookedFirst,

    [Description("Photo {Number}, {At}")]
    [Holes(typeof(PhotoTakenHoles))]
    Photo,

    [Description("Photo {Number}, {At}, which the person asked for")]
    [Holes(typeof(PhotoTakenHoles))]
    AskedPhoto,

    [Description("- RF-DETR found: {Words}")]
    [Holes(typeof(JustWordsHoles))]
    FoundOne,

    [Description("- RF-DETR found nothing it is sure of.")]
    FoundNothing,

    [Description("- Not read by itself, so what it shows isn't known.")]
    NotRead,

    [Description("- {Stage}, people counted: {People}. It said: {Said}")]
    [Holes(typeof(ReadingHoles))]
    Reading,

    [Description("- {Stage}, people counted: {People}.")]
    [Holes(typeof(CountedHoles))]
    Whole,

    [Description("- This reading failed, so what it would have said isn't known.")]
    ReadingFailed,

    [Description("- A reading that couldn't tell.")]
    CouldNotTell,

    [Description("- Only those words were kept of this reading.")]
    OnlyWords,

    [Description("- From {From} to {To}, {Who}: {Did}. {What}")]
    [Holes(typeof(StepHoles))]
    Step,

    [Description("- Person: {Words}")]
    [Holes(typeof(JustWordsHoles))]
    Person,

    [Description("- Animal or thing: {Words}")]
    [Holes(typeof(JustWordsHoles))]
    Other,

    [Description("- Open or changed: {Words}")]
    [Holes(typeof(JustWordsHoles))]
    Changed,

    [Description("- It couldn't see: {Words}")]
    [Holes(typeof(JustWordsHoles))]
    CannotSee,

    [Description("- Something may have been there that isn't in this reading.")]
    MayBeMore,

    [Description("- Its own words were left out, since writing in the photo may have given it those.")]
    WordsLeftOut,

    [Description("Scene: {Words}")]
    [Holes(typeof(JustWordsHoles))]
    Scene,

    [Description("No scene that can be read is kept with this event.")]
    NoScene,

    [Description("the motion sensor")] MotionSensor,

    [Description("the radar")] Radar,

    [Description("the motion sensor and the radar")]
    BothSensors,

    [Description("no sensor")] NoSensor,

    [Description("not known")] NotCounted,

    [Description("nothing")] NoWords,

    [Description("First quick look")] FirstStage,

    [Description("Look")] LookStage,

    [Description("A question about it")] QuestionStage,

    [Description("A closer look at a part")]
    CloserStage,

    [Description("What happened over the last few photos")]
    ActionStage
}
