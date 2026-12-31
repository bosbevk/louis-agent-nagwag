using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Visits;

namespace Nagwag.Bench.Checks.Messages.Visits;

/// <summary>What the program says while it plays kept photos through a visit.</summary>
public enum VisitsUserText
{
    [Description("""
        Usage: visits <folder> <how many photos> <apart|together> <numbers of those with people, or none> <results>
        """)]
    HowTo,

    [Description("The results tell of private photos, so their folder can't be in the repository.")]
    ResultsInTheRepository,

    [Description("The folder has fewer photos than that, so nothing was asked.")] PhotosMissing,

    [Description("The Looking agent's model isn't on this computer, so no photo was read.")] NotThisComputer,

    [Description("""
        The person finder didn't start ({Why}), so nothing was asked. Its folder is Spotter:Folder in the settings.
        {Fault}: {Told}
        """)]
    [Holes(typeof(NoFinderHoles))]
    NoFinder,

    [Description("""
        {Way}: {Played} of {Asked} photos played. Sure {Sure}, maybe {Maybe}, nobody {Nobody}, can't tell {CannotTell}.
        On photos with nobody: sure in {SureWrong}; maybe in {MaybeWrong}; the chat tells of people in {ToldWrong};
        the Manager reads of people in {ManagerWrong}.
        Photos with people that were missed: {Missed}.
        Seconds to the short answer: {AnswerMedian} median, {AnswerLongest} longest.
        Seconds to the full reading: {DoneMedian} median, {DoneLongest} longest.
        """)]
    [Holes(typeof(VisitCountsHoles))]
    Counts,

    [Description("""

        photo {Number}, people really there: {HasPeople}, verdict {Verdict}, finder {Finder}, model {Model},
        short answer {Answered} s, full reading {Seconds} s
        {Lines}
        """)]
    [Holes(typeof(VisitPhotoHoles))]
    Photo
}
