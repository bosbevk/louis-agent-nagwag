using Nagwag.Packs.Watch.Movements.Story.Room.Members.Fixed;
using Nagwag.Packs.Watch.Reading.Story;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Members.Fixed;

/// <summary>A gate, a bridge or a fence is always there, so only that one turned is news.</summary>
public sealed class FixedThingsTests
{
    private const string InBlue = "person jacket blue none shoes ?";

    /// <summary>
    /// A small model writes something as changed of every photo, with somebody there and with nobody. None of it says
    /// more than that the fixed things of the place are where they were.
    /// </summary>
    [Test]
    public void WhatASmallModelCallsChanged_IsNoNews()
    {
        var visit = new PlayedVisit();
        var told = new List<string>
        {
            Look("metal gate is visible", "metal gate", "stands between trees", InBlue),
            Look("wooden bridge is visible", "wooden bridge", "spans over terrain", InBlue),
            Look("wooden fence is visible", "wooden fence", "spans across terrain", InBlue),
            Look("metal gate is open", "metal gate", "stands open"),
            Look("metal gate is open", "metal gate", "stands open")
        };

        Assert.That(told, Has.None.Contains("is visible").And.None.Contains("is open"));
        Assert.That(visit.Story, Does.Not.Contain("is visible"));

        string Look(string changed, string name, string does, params string[] people)
        {
            var said = visit.See(new StoryReading(people.Length, false,
                [.. people.Select(looks => Who(looks, "standing"))], [What("thing orange large", name, does)], changed,
                ""));
            Assert.That(visit.TakeScene().Scene.News.Where(news => news.What is not null), Is.Empty, changed);
            return said;
        }
    }

    /// <summary>A gate is told when it turns, whether its own entry says so or the line of changes.</summary>
    [TestCase("gate is closed", "", "gate is open", "", true)]
    [TestCase("", "is closed", "gate is open", "stands open", true)]
    [TestCase("", "stands open", "metal gate is shut", "", true)]
    [TestCase("", "stands open", "gate is open", "stands open", false)]
    [TestCase("", "stands", "gate is open", "stands open", false)]
    public void AGateThatTurned_IsNews(string changed, string does, string changedLater, string doesLater,
        bool isNews)
    {
        var visit = new PlayedVisit();
        See(changed, does);
        See(changedLater, doesLater);

        Assert.That(visit.TakeScene().Scene.News.Any(news => news.What is not null), Is.EqualTo(isNews));

        void See(string line, string state) => visit.See(new StoryReading(0, false, [], [
            What("thing orange large", "metal gate", state)
        ], line, ""));
    }

    /// <summary>A line is about a fixed thing only when it names nothing else and says nothing unknown of it.</summary>
    [TestCase("metal gate is visible", "gate")]
    [TestCase("The open gate", "gate")]
    [TestCase("garage door stands open on the left", "door")]
    [TestCase("gate and wooden fence are visible", "gate")]
    [TestCase("a fence is seen behind a car", "fence")]
    [TestCase("a box near the gate", null)]
    [TestCase("the gate is open and a ladder stands there", null)]
    [TestCase("dog jumps the fence", null)]
    [TestCase("gate has a hole", null)]
    [TestCase("gate key", null)]
    [TestCase("", null)]
    public void ALine_IsAboutAFixedThing(string line, string? name) => Assert.That(FixedThings.FindKind(line),
        Is.EqualTo(name is null ? null : FixedThings.FindKind(name)));

    /// <summary>A broken gate, a burning fence or a new box is news the first time it is read.</summary>
    [TestCase("gate is broken")]
    [TestCase("fence is on fire")]
    [TestCase("a box stands by the gate")]
    public void WhatIsReallyNew_IsTold(string changed)
    {
        var visit = new PlayedVisit();

        var told = visit.See(new StoryReading(0, false, [], [], changed, ""));

        Assert.That(told, Does.Contain(changed[2..]));
    }
}
