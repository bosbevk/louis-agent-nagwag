using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.AtOnce;

/// <summary>What a model's words have to say for a warning, and what sounds like it and is none.</summary>
public sealed class WarningWordsTests
{
    /// <summary>What warns, by the sort of warning, one way to say it on each line.</summary>
    private static readonly Dictionary<Sort, string> Warning = new()
    {
        [Sort.Weapon] = """
            big knife
            two knives
            bolt cutters
            boltcutter
            boltcutters
            crow bar
            crowbar, backpack
            long iron rod
            metal rod
            tyre iron
            pickaxe
            spear
            assegai
            sjambok
            AK-47
            chisel
            swings an axe
            not clear, maybe a knife
            no, a knife
            not a phone but a gun
            no bag, holds a gun
            not letting go of the knife
            glue gun and a knife
            """,
        [Sort.GettingIn] = """
            tries the gate handle
            tried the door
            is pulling on the car door
            lifts the gate off its rail
            fiddles with the lock
            tampers with the lock
            bends the bars
            reaches through the gate
            kicks the gate
            kicked the big green gate
            opens the gate
            wants to open the gate
            pushes hard at the open gate
            pushes the gate near the pram
            pushes his shoulder to the gate
            pushes a pram past the gate, then shakes the gate
            stands at the gate, pulling on it
            smashes a chair against the window
            climbs through a window
            picks the lock
            """,
        [Sort.Climbing] = """
            climbs the wall
            climbed the fence
            is climbing over
            goes over the wall
            went over the wall
            gets over the wall
            is getting quickly over the fence
            hops over the wall
            hops over
            scrambles over the gate
            scrambles over
            stands on top of the wall
            has one leg over the wall
            jumps the fence
            """
    };

    /// <summary>What sounds like a warning and is none of any sort.</summary>
    private const string Harmless = """
        stands by the open gate
        walks through the open gate
        stands with the gate open
        pushes a pram past the gate
        stands at the gate pushing a pram
        pulls a suitcase to the car
        kicks a ball near the gate
        lifts a box into the van
        tries to push the pram past the gate
        no weapon
        no weapons seen
        no visible weapon
        can't see any weapon
        not a knife
        no gun or knife
        glue gun
        golf club
        chocolate bar
        umbrella
        goes over to the gate
        goes to the wall and looks over
        bends down to the dog near the gate
        hops over a puddle
        climbs the stairs
        climbs into the car
        walks past the gate
        """;

    /// <summary>Each of them is the one sort of warning it stands under, or none.</summary>
    [TestCaseSource(nameof(All))]
    public void WhatWarns_IsToldFromWhatOnlySoundsLikeIt(string words, Sort? expected)
    {
        Sort[] found =
        [
            .. WarningWords.FindWeapons(words).Select(_ => Sort.Weapon),
            .. WarningWords.FindWaysTried(words).Select(_ => Sort.GettingIn),
            .. WarningWords.FindClimbed(words).Select(_ => Sort.Climbing)
        ];

        Assert.That(found.Distinct(), Is.EqualTo(expected is { } sort ? new[] { sort } : []));
    }

    /// <summary>The same thing in other words has one name, and another thing has another.</summary>
    [TestCase("knife", "two knives", true)]
    [TestCase("gun", "a pistol", true)]
    [TestCase("screwdriver", "knife", false)]
    public void OneThing_HasOneName(string words, string others, bool isSame) =>
        Assert.That(WarningWords.FindWeapons(words).SequenceEqual(WarningWords.FindWeapons(others)),
            Is.EqualTo(isSame));

    private static IEnumerable<TestCaseData> All() =>
    [
        .. Warning.SelectMany(sort => sort.Value.Split('\n', StringSplitOptions.TrimEntries)
            .Select(words => new TestCaseData(words, sort.Key))),
        .. Harmless.Split('\n', StringSplitOptions.TrimEntries).Select(words => new TestCaseData(words, null))
    ];

    /// <summary>The sorts of warning that go by a model's words.</summary>
    public enum Sort
    {
        /// <summary>A weapon or a tool to break in with.</summary>
        Weapon,

        /// <summary>A gate, a door or a car that is tried.</summary>
        GettingIn,

        /// <summary>A wall or a fence that is climbed.</summary>
        Climbing
    }
}
