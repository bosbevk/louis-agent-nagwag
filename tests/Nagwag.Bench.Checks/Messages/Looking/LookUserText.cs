using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Looking;
using Nagwag.Bench.Checks.Messages.Holes.Looking.Runs;
using Nagwag.Bench.Checks.Messages.Holes.Looking.Table;

namespace Nagwag.Bench.Checks.Messages.Looking;

/// <summary>What the model trial says to the person who started it.</summary>
public enum LookUserText
{
    [Description("""
        Say which folder, the one with cases.json and its photos. From the repository's root:
          dotnet run --project tests/Nagwag.Bench.Checks -- looks <folder> --count
            says how many calls there would be and the most they can cost; it asks nothing and needs no key
          dotnet run --project tests/Nagwag.Bench.Checks -- looks <folder>
            asks the models, and keeps every answer in results.json in that folder
        """)]
    HowToRun,

    [Description("cases.json or one of its photos can't be read: {Reason}")]
    [Holes(typeof(LookWhyHoles))]
    CasesNotRead,

    [Description("There is no case in cases.json.")]
    [Holes(typeof(LookCaseHoles))]
    NoCases,

    [Description("Two cases in cases.json have the same id.")]
    [Holes(typeof(LookCaseHoles))]
    RepeatedId,

    [Description("""
        Case '{Id}' lacks something: photos (a same case needs two or more), a story, looks, or its steps.
        """)]
    [Holes(typeof(LookCaseHoles))]
    CaseIncomplete,

    [Description("Case '{Id}' has a photo that is no PNG and no JPEG.")]
    [Holes(typeof(LookCaseHoles))]
    PhotoNotRead,

    [Description("{Model}: {Calls} calls, at most {Dollars}.")]
    [Holes(typeof(LookCountHoles))]
    CountOfModel,

    [Description("In all {Calls} calls, at most {Dollars}. A run stops itself before it could pass {Limit}.")]
    [Holes(typeof(LookAllHoles))]
    CountOfAll,

    [Description("{Path} is already there, and its answers were paid for. Move it away first. Nothing was asked.")]
    [Holes(typeof(LookFileHoles))]
    AlreadyKept,

    [Description("{Model} has no price, so nothing was asked.")]
    [Holes(typeof(LookModelHoles))]
    NoPrice,

    [Description("It stopped: the next call could take the run past {Limit}.")]
    [Holes(typeof(LookLimitHoles))]
    LimitReached,

    [Description("It stopped: what a call cost isn't known.")]
    CostUnknown,

    [Description("It stopped: the credit is used up. The model's side said your credit balance is too low.")]
    CreditUsedUp,

    [Description("It stopped: {Count} calls in a row failed, the last one {Reason}.")]
    [Holes(typeof(LookFailuresHoles))]
    FailedInARow,

    [Description("You stopped it.")]
    Stopped,

    [Description("results.json can't be written: {Reason}")]
    [Holes(typeof(LookWhyHoles))]
    NotSaved,

    [Description("""
        model               story    right wrong unsure failed missed made up  seconds (middle, slowest)  dollars
        """)]
    TableHead,

    [Description("""
        {Model} {Story} {Right} {Wrong} {Unsure} {Failed} {Missing} {MadeUp}  {Middle} {Slowest}  {Dollars}
        """)]
    [Holes(typeof(LookRowHoles))]
    TableRow,

    [Description("with")]
    WithStory,

    [Description("without")]
    WithoutStory,

    [Description("Wrong ones, to look at:")]
    WrongOnes,

    [Description("  {Model}, {Story} the story, case {Case}: {Files}")]
    [Holes(typeof(LookWrongHoles))]
    WrongOne,

    [Description("""
        Spent {Dollars}. Failed calls are in no total; they could have cost up to {Failed} more.
        Every answer is in {Path}.
        """)]
    [Holes(typeof(LookSpentHoles))]
    Spent
}
