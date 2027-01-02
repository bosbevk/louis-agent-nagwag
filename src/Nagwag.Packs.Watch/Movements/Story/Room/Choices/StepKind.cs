namespace Nagwag.Packs.Watch.Movements.Story.Room.Choices;

/// <summary>What happened in one step of a visit, as code found it by holding a look against the one before.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum StepKind
{
    /// <summary>Somebody or something is seen for the first time in the visit.</summary>
    Came,

    /// <summary>One who had gone is seen again.</summary>
    CameBack,

    /// <summary>One was on the way out, and isn't there any more.</summary>
    Left,

    /// <summary>One isn't there any more, and no picture showed them leaving.</summary>
    LostSight,

    /// <summary>One may as well be somebody or something else.</summary>
    Unsure,

    /// <summary>Somebody has no number yet, since they may be one of the visit.</summary>
    NotPlaced,

    /// <summary>One without a number turns out to look like one of the visit.</summary>
    TurnedOutKnown,

    /// <summary>One without a number turns out to be nobody of the visit.</summary>
    TurnedOutNew,

    /// <summary>One stands, sits or moves otherwise than before.</summary>
    Posture,

    /// <summary>One is in another place.</summary>
    Moved,

    /// <summary>One holds something that they didn't.</summary>
    PickedUp,

    /// <summary>One doesn't hold any more what they held.</summary>
    PutDown,

    /// <summary>One does something they weren't told of doing.</summary>
    Does,

    /// <summary>One went another way than they were told of, by the person finder's boxes alone.</summary>
    Went,

    /// <summary>The look counts more people than it could point out, and than the person was told of.</summary>
    MorePeople,

    /// <summary>More people are there than are told of one by one, or many more than were told of.</summary>
    Crowd,

    /// <summary>All of such a crowd have gone.</summary>
    AllGone,

    /// <summary>Somebody may be there whom the look can't point out, or it couldn't count the people.</summary>
    MayBeSomebody,

    /// <summary>Something stands open or changed.</summary>
    StandsOpen,

    /// <summary>Writing in the picture seems meant for whoever reads it.</summary>
    WritingToYou,

    /// <summary>One has what looks like a weapon or a tool to break in with.</summary>
    HasAWeapon,

    /// <summary>One seems to try a gate, a door or a car.</summary>
    TriesToGetIn,

    /// <summary>One seems to climb a wall or a fence.</summary>
    Climbs,

    /// <summary>One seems to have a covered face, at night.</summary>
    CoversTheirFace,

    /// <summary>One is there for longer than a person set.</summary>
    StaysLong
}
