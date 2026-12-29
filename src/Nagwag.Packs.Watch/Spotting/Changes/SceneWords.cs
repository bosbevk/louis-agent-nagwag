using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Changes;

/// <summary>The one short line a person reads for a change.</summary>
public static class SceneWords
{
    /// <summary>What this change is called on the screen.</summary>
    public static string Of(SceneChange change)
    {
        var isPerson = change.Who == SpottedKind.Person;
        return change switch
        {
            { What: SceneChangeKind.Moved, From: { } from, Place: { } to } => MessageText.Format(
                (isPerson, change.InView) switch
                {
                    (true, 1) => SceneMessage.ThePersonWent,
                    (true, _) => SceneMessage.APersonWent,
                    (false, 1) => SceneMessage.TheAnimalWent,
                    _ => SceneMessage.AnAnimalWent
                }, new MovedHoles(PartOf(from), PartOf(to))),
            { What: SceneChangeKind.Came, InView: 1, Place: { } place } => MessageText.Format(
                isPerson ? SceneMessage.Person : SceneMessage.Animal, new PlaceHoles(WhereOf(place))),
            { What: SceneChangeKind.Came, Place: { } place } => MessageText.Format(
                isPerson ? SceneMessage.AnotherPerson : SceneMessage.AnotherAnimal,
                new AnotherHoles(WhereOf(place), NumberOf(change.InView))),
            { InView: 0 } => MessageText.Format(isPerson ? SceneMessage.NoPersonNow : SceneMessage.NoAnimalNow),
            { InView: 1 } => MessageText.Format(isPerson ? SceneMessage.OnePerson : SceneMessage.OneAnimal),
            _ => MessageText.Format(isPerson ? SceneMessage.People : SceneMessage.Animals,
                new CountHoles(NumberOf(change.InView)))
        };
    }

    /// <summary>How many there are, in a word as long as it is short.</summary>
    private static string NumberOf(int count) => count switch
    {
        2 => MessageText.Format(SceneMessage.Two),
        3 => MessageText.Format(SceneMessage.Three),
        4 => MessageText.Format(SceneMessage.Four),
        5 => MessageText.Format(SceneMessage.Five),
        _ => count.ToString(CultureInfo.InvariantCulture)
    };

    /// <summary>Where somebody is, as a person says it.</summary>
    private static string WhereOf(FirstPlace place) => MessageText.Format(place switch
    {
        FirstPlace.Left => SceneMessage.OnTheLeft,
        FirstPlace.Right => SceneMessage.OnTheRight,
        _ => SceneMessage.InTheMiddle
    });

    /// <summary>The part of the picture by itself, for where somebody came from and went to.</summary>
    private static string PartOf(FirstPlace place) => MessageText.Format(place switch
    {
        FirstPlace.Left => SceneMessage.Left,
        FirstPlace.Right => SceneMessage.Right,
        _ => SceneMessage.Middle
    });
}
