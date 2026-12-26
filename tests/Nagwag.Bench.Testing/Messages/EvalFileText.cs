using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Testing.Messages.Holes.Files;
// NUnit, which this whole library uses, has an attribute of the same name.
using DescriptionAttribute = System.ComponentModel.DescriptionAttribute;

namespace Nagwag.Bench.Testing.Messages;

/// <summary>Why an eval file is refused: where it is wrong, and how to write it right.</summary>
public enum EvalFileText
{
    [Description("The eval file is wrong at {Place} (line {Line}): {Reason}")]
    [Holes(typeof(FaultOfShapeHoles))]
    FaultOfShape,

    [Description("The eval file is wrong at {Place}: {Reason}")]
    [Holes(typeof(FaultOfMeaningHoles))]
    FaultOfMeaning,

    [Description("'{Word}' isn't one of: {Choices}.")]
    [Holes(typeof(NotAChoiceHoles))]
    NotAChoice,

    [Description("What a call is given is a whole number or words.")]
    NotAnArgument,

    [Description("There is no conversation in it, so it would prove nothing.")]
    NoConversations,

    [Description("""
        '{Id}' can't be an id. A run's file is named for it, so it holds only small letters, digits and hyphens.
        """)]
    [Holes(typeof(NotAnIdHoles))]
    NotAnId,

    [Description("'all' can't be an id. Typed in the command, it asks for every conversation.")]
    IdMeansAll,

    [Description("'trial' can't be an id. Typed in the command, it asks for the judge's own trial.")]
    IdMeansTrial,

    [Description("The id '{Id}' is used twice.")]
    [Holes(typeof(IdUsedTwiceHoles))]
    IdUsedTwice,

    [Description("A conversation is played at least once.")]
    NoRepeats,

    [Description("The conversation has no turns, so it would prove nothing.")]
    NoTurns,

    [Description("The turn is empty. Write what the person types.")]
    EmptyTurn,

    [Description("'{Fact}' is marked on every turn it can be, so no turn names it.")]
    [Holes(typeof(AlwaysMarkedHoles))]
    AlwaysMarked,

    [Description("'picture first' needs an expected call, or there is nothing for the picture to come before.")]
    PictureBeforeNothing,

    [Description("'picture first' can't go with 'no picture' or 'no tool'.")]
    PictureAndNone,

    [Description("'no tool' can't go with an expected call.")]
    CallAndNoTool,

    [Description("'read presence' can't go with 'no tool'.")]
    ReadAndNoTool,

    [Description("'photos' is how many should open, so it is never below 0.")]
    PhotosBelowNone,

    [Description("'no picture' can't go with a photo that should open.")]
    PhotoAndNoPicture,

    [Description("'no tool' can't go with a photo: the agent calls a tool to show one.")]
    PhotoAndNoTool,

    [Description("'photo once' and 'view once' can't go with more than one photo.")]
    PhotosAndOnce,

    [Description("'photo once' can't go with 'view once': each rules out the other's tool.")]
    PhotoOnceAndViewOnce,

    [Description("'people unknown' needs 'view once' and a photo that should open, or there is no reading to go by.")]
    PeopleUnknownWithNoReading,

    [Description("The quote is empty. Write the words the answer must hold.")]
    EmptyQuote,

    [Description("The criterion is empty. Write what must be true of the answer.")]
    EmptyCriterion,

    [Description("The same criterion already stands in this turn.")]
    CriterionTwice,

    [Description("There is a null here where something should stand.")]
    NullInAList
}
