using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Judging.Files;
using Nagwag.Bench.Testing.Messages.Holes.Files;

namespace Nagwag.Bench.Checks.Messages;

/// <summary>Why the file of the judge's trial is refused: where it is wrong, and what is wrong there.</summary>
public enum TrialFileText
{
    [Description("The judge's trial file is wrong at {Place} (line {Line}): {Reason}")]
    [Holes(typeof(FaultOfShapeHoles))]
    FaultOfShape,

    [Description("The judge's trial file is wrong at {Place}: {Reason}")]
    [Holes(typeof(FaultOfMeaningHoles))]
    FaultOfMeaning,

    [Description("The eval file asks no such thing of '{Conversation}', letter for letter.")]
    [Holes(typeof(CriterionNotAskedHoles))]
    CriterionNotAsked,

    [Description("No answer here should be marked 'not met' for something the eval file asks: {Criterion}")]
    [Holes(typeof(NoWeakAnswerHoles))]
    NoWeakAnswer,

    [Description("Every answer here should be marked 'not met', so a judge that always says no would pass.")]
    NoGoodAnswer
}
