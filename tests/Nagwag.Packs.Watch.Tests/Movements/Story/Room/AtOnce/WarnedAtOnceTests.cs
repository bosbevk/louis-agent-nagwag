using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Reading.People.Details;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.AtOnce;

/// <summary>What the program warns of by itself, whatever an AI makes of it, each once while somebody stays.</summary>
public sealed class WarnedAtOnceTests
{
    private const string Man = "man hoodie black none boots 1";

    /// <summary>What somebody holds or does is a warning when it is on the list, and nothing else is.</summary>
    [TestCase("stands", "big knife", "Man 1 has what looks like a weapon or a break-in tool: big knife.")]
    [TestCase("stands", "bolt cutters", "Man 1 has what looks like a weapon or a break-in tool: bolt cutters.")]
    [TestCase("swings an axe", "", "Man 1 has what looks like a weapon or a break-in tool: swings an axe.")]
    [TestCase("tries the gate handle", "", "Man 1 seems to try a gate, door or car: tries the gate handle.")]
    [TestCase("is pulling on the car door", "", "Man 1 seems to try a gate, door or car: is pulling on the car door.")]
    [TestCase("climbs through a window", "", "Man 1 seems to try a gate, door or car: climbs through a window.")]
    [TestCase("climbs the wall", "", "Man 1 seems to climb a wall or fence: climbs the wall.")]
    [TestCase("is climbing over", "", "Man 1 seems to climb a wall or fence: is climbing over.")]
    [TestCase("climbs the stairs", "", null)]
    [TestCase("climbs into the car", "", null)]
    [TestCase("walks past the gate", "umbrella", null)]
    [TestCase("pushes a trolley", "chocolate bar", null)]
    public void WhatIsOnTheList_IsAWarning(string does, string holds, string? warning)
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man, "standing"));

        var told = visit.See(Who(Man, "standing", does, holds));
        var warned = CountWarnings(visit);
        var again = visit.See(Who(Man, "standing", does, holds));

        Assert.That(warned, Is.EqualTo(warning is null ? 0 : 1), told);
        if (warning is not null) Assert.That(told, Does.EndWith(warning));
        Assert.That(again, Is.Empty);
    }

    /// <summary>A covered face is a warning only at night, and glasses never are.</summary>
    [TestCase(FaceKind.CoveredFace, true, 1)]
    [TestCase(FaceKind.CoveredFace, false, 0)]
    [TestCase(FaceKind.Glasses, true, 0)]
    [TestCase(FaceKind.CannotTell, true, 0)]
    public void ACoveredFace_IsAWarningAtNight(FaceKind face, bool isNight, int warnings)
    {
        // The played visits are at two in the afternoon.
        var list = AtOnceList.Default with { NightFrom = TimeSpan.FromHours(isNight ? 13 : 18) };
        var visit = new PlayedVisit(RoomLimits.Default with { AtOnce = list });
        var details = PersonDetails.NotSeen with { Face = face };

        visit.See(Who(Man) with { Details = details });
        var atFirst = CountWarnings(visit);
        var told = visit.See(Who(Man) with { Details = details });

        Assert.That((atFirst, CountWarnings(visit)), Is.EqualTo((0, warnings)), told);
        if (warnings > 0) Assert.That(told, Does.EndWith("seems to have a covered face."));
    }

    /// <summary>One reading alone is no covered face, in the warning and in the scene, and two in a row are.</summary>
    [TestCase(FaceKind.CoveredFace, 1)]
    [TestCase(FaceKind.BareFace, 0)]
    [TestCase(FaceKind.CannotTell, 0)]
    public void ACoveredFace_TakesTwoReadingsInARow(FaceKind between, int warnings)
    {
        var night = AtOnceList.Default with { NightFrom = TimeSpan.FromHours(13) };
        var visit = new PlayedVisit(RoomLimits.Default with { AtOnce = night });
        visit.See(Who(Man) with { Details = PersonDetails.NotSeen with { Face = FaceKind.CoveredFace } });
        var first = visit.Scene;

        visit.See(Who(Man) with { Details = PersonDetails.NotSeen with { Face = between } });

        Assert.That(CountWarnings(visit), Is.EqualTo(warnings));
        Assert.That(first, Does.Not.Contain("face covered"));
        Assert.That(visit.Scene.Contains("face covered", StringComparison.Ordinal), Is.EqualTo(warnings > 0));
    }

    /// <summary>Somebody who stays is told of once, after the time that is set and never at it.</summary>
    [Test]
    public void SomebodyWhoStays_IsToldOfOnce()
    {
        var visit = new PlayedVisit();
        // The looks are three seconds apart, so the one of two minutes is number forty-one.
        var early = Enumerable.Range(0, 41).Sum(_ => CountAfter(visit));

        var told = visit.See(Who(Man));
        var warned = CountWarnings(visit);
        var later = Enumerable.Range(0, 5).Sum(_ => CountAfter(visit));

        Assert.That((early, warned, later), Is.EqualTo((0, 1, 0)));
        Assert.That(told, Does.EndWith("has been here for more than 2 minutes."));
    }

    /// <summary>A part that is turned off warns of nothing.</summary>
    [Test]
    public void APartThatIsOff_WarnsOfNothing()
    {
        var list = AtOnceList.Default with
        {
            Weapon = false,
            GettingIn = false,
            Climbing = false
        };
        var visit = new PlayedVisit(RoomLimits.Default with { AtOnce = list });

        visit.See(Who(Man, "standing", "tries the gate", "knife"));
        var first = CountWarnings(visit);
        visit.See(Who(Man, "standing", "climbs the wall", "knife"));

        Assert.That(first + CountWarnings(visit), Is.Zero);
    }

    /// <summary>A cat on the wall is no warning.</summary>
    [Test]
    public void AnAnimal_IsNoWarning()
    {
        var visit = new PlayedVisit();

        visit.See(What("cat black small", "black cat", "climbs the wall"));

        Assert.That(CountWarnings(visit), Is.Zero);
    }

    /// <summary>The night goes over midnight, by the clock where the person is.</summary>
    [TestCase(15, false)]
    [TestCase(16, true)]
    [TestCase(3, true)]
    [TestCase(4, false)]
    public void TheNight_IsByTheClockOfThePerson(int hourInUtc, bool isNight)
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("two", TimeSpan.FromHours(2), "two", "two");
        var list = AtOnceList.Default with { Zone = zone };

        Assert.That(list.IsNight(new DateTimeOffset(2026, 12, 28, hourInUtc, 0, 0, TimeSpan.Zero)),
            Is.EqualTo(isNight));
    }

    private static int CountAfter(PlayedVisit visit)
    {
        visit.See(Who(Man));
        return CountWarnings(visit);
    }

    private static int CountWarnings(PlayedVisit visit) => visit.Last.Untold.Count(step => step.IsWarning);
}
