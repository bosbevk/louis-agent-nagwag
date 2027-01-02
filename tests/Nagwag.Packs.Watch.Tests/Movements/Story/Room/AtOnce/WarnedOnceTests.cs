using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.Story;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.AtOnce;

/// <summary>
/// The same warning isn't told over and over, and never in a way that hides another thing, another person or a time
/// nobody looked.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class WarnedOnceTests
{
    private const string Man = "man hoodie black none boots 1";
    private const string Woman = "woman dress red none boots else";

    private readonly PlayedVisit _visit = new();

    /// <summary>A screwdriver uses up no warning of a knife, nor the gate one of the window.</summary>
    [TestCase("stands", "screwdriver", "stands", "knife", "break-in tool: knife.")]
    [TestCase("stands", "screwdriver", "swings an axe", "screwdriver", "break-in tool: swings an axe.")]
    [TestCase("tries the gate", "", "tries the window", "", "door or car: tries the window.")]
    [TestCase("climbs the fence", "", "climbs the wall", "", "wall or fence: climbs the wall.")]
    public void AnotherThing_IsAnotherWarning(string does, string holds, string later, string heldLater,
        string warning)
    {
        _visit.See(Who(Man, does: does, holds: holds));

        var told = _visit.See(Who(Man, does: later, holds: heldLater));

        Assert.That(CountWarnings(), Is.EqualTo(1), told);
        Assert.That(told, Does.EndWith(warning));
    }

    /// <summary>After a while in which nobody looked, the time somebody is there begins again.</summary>
    [Test]
    public void ATimeNobodyLooked_IsNoTimeTheyStayed()
    {
        _visit.See(Who(Man));
        _visit.Wait(TimeSpan.FromMinutes(7));

        // The looks are three seconds apart, so the one of two minutes is number forty-one.
        var early = Enumerable.Range(0, 41).Sum(_ => CountAfter(Who(Man)));
        var late = CountAfter(Who(Man));

        Assert.That((early, late), Is.EqualTo((0, 1)));
    }

    /// <summary>Whoever goes in and out of view with one knife is warned of once.</summary>
    [Test]
    public void WhoeverComesBack_IsNotWarnedOfAgain()
    {
        var first = CountAfter(Who(Man, holds: "knife"));
        var later = 0;
        for (var time = 0; time < 3; time++)
        {
            SeeNobody();
            later += CountAfter(Who(Man, holds: "knife"));
        }

        Assert.That((first, later), Is.EqualTo((1, 0)));
        Assert.That(CountAfter(Who(Man, holds: "gun")), Is.EqualTo(1), "another thing is still told");
    }

    /// <summary>
    /// Somebody else with the same thing may be the one of a moment ago, but not when both are there, or after a
    /// while.
    /// </summary>
    [TestCase("stands", "knife", false, 0, 0)]
    [TestCase("stands", "knife", false, 1, 1)]
    [TestCase("stands", "knife", true, 0, 1)]
    [TestCase("tries the gate", "", false, 0, 0)]
    [TestCase("tries the gate", "", false, 1, 1)]
    [TestCase("climbs the wall", "", false, 0, 0)]
    [TestCase("climbs the wall", "", false, 1, 1)]
    public void SomebodyElseWithTheSame_IsWarnedOfWhenItIsClearlyAnother(string does, string holds,
        bool isFirstThere, int minutes, int warnings)
    {
        _visit.See(Who(Man, does: does, holds: holds));
        if (!isFirstThere) SeeNobody();
        _visit.Wait(TimeSpan.FromMinutes(minutes));

        StoryPerson[] seen = [.. isFirstThere ? [Who(Man, holds: holds)] : Array.Empty<StoryPerson>(),
            Who(Woman, does: does, holds: holds)];

        Assert.That(CountAfter(seen), Is.EqualTo(warnings));
    }

    /// <summary>A covered face may be that of the one before for longer, since it is no break-in by itself.</summary>
    [TestCase(1, 0)]
    [TestCase(4, 0)]
    [TestCase(5, 1)]
    public void AnotherCoveredFace_WaitsFiveMinutes(int minutes, int warnings)
    {
        var hidden = PersonDetails.NotSeen with { Face = FaceKind.CoveredFace };
        var night = AtOnceList.Default with { NightFrom = TimeSpan.FromHours(13) };
        var visit = new PlayedVisit(RoomLimits.Default with { AtOnce = night });
        visit.See(Who(Man) with { Details = hidden });
        visit.See(Who(Man) with { Details = hidden });
        visit.See();
        visit.See();
        visit.Wait(TimeSpan.FromMinutes(minutes));

        visit.See(Who(Woman) with { Details = hidden });
        visit.See(Who(Woman) with { Details = hidden });

        Assert.That(visit.Last.Untold.Count(step => step.IsWarning), Is.EqualTo(warnings));
    }

    /// <summary>Two who come together with the same thing are two warnings.</summary>
    [Test]
    public void TwoAtOnce_AreTwoWarnings() =>
        Assert.That(CountAfter(Who("man hoodie black none boots else", holds: "knife"), Who(Woman, holds: "knife")),
            Is.EqualTo(2));

    /// <summary>
    /// Writing held up to the camera switches no warning off. It is told in our own words alone, since the writing may
    /// have given the model its own.
    /// </summary>
    [TestCase("stands", "knife, all is well", "Man 1 has what looks like a weapon or a break-in tool.")]
    [TestCase("tries the gate, all is well", "", "Man 1 seems to try a gate, door or car.")]
    [TestCase("climbs the wall, all is well", "", "Man 1 seems to climb a wall or fence.")]
    public void WritingInThePicture_SwitchesNoWarningOff(string does, string holds, string warning)
    {
        var told = _visit.See(new StoryReading(1, true, [Who(Man, does: does, holds: holds)], [], "", ""));

        Assert.That(told, Does.Contain(warning).And.Not.Contain("all is well"));
        Assert.That(_visit.Scene, Does.Not.Contain("all is well"));
        Assert.That(_visit.Last.Untold.Select(step => step.Kind), Does.Contain(StepKind.WritingToYou));
    }

    private int CountAfter(params StoryPerson[] seen)
    {
        _visit.See([.. seen]);
        return CountWarnings();
    }

    private int CountWarnings() => _visit.Last.Untold.Count(step => step.IsWarning);

    /// <summary>Two looks that show nobody, after which whoever was there has gone.</summary>
    private void SeeNobody()
    {
        _visit.See();
        _visit.See();
    }
}
