using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.People.Matching;

/// <summary>
/// Somebody left, and whoever comes next plainly wears another top. That is somebody else, whatever number the reader
/// gives them.
/// </summary>
public sealed class AnotherTopTests
{
    private const string Her = "woman shirt blue none shoes ?";
    private const string BlueJacket = "person jacket blue none shoes ?";

    /// <summary>
    /// The second visitor is read as a man once and as a person after that, with the first one's number, in a jacket
    /// that turns from red to orange. They are one new person through all of it.
    /// </summary>
    [Test]
    public void TheSecondVisitor_IsNeverTheFirst()
    {
        var visit = AfterHer();
        string[] looks =
        [
            "man jacket red none shoes else", "person jacket red none shoes 1", "person jacket orange none shoes 1"
        ];
        List<(int?, bool)> named = [];
        foreach (var look in looks)
        {
            visit.See(Who(look, "standing"));
            var who = visit.Last.People.Single();
            named.Add((who.Number, who.OnlyLooksAlike && !who.IsStillHere));
        }

        Assert.That(named, Is.EqualTo(new (int?, bool)[] { (2, false), (2, false), (2, false) }),
            "one new person, of whom no doubt has to be told");
        Assert.That(visit.Story, Does.Not.Contain("looks like"));
    }

    /// <summary>
    /// Somebody in a blue jacket is read as a woman in a blue dress, and goes. Whoever comes next in a red jacket is
    /// new, with no doubt to tell, though the reader calls both number 1 and both wear a jacket.
    /// </summary>
    [Test]
    public void RedAfterBlue_IsSomebodyNew()
    {
        var visit = new PlayedVisit();
        visit.See(Who("person jacket blue none shoes ?", "standing", "stands near metal gate", spot: "left"));
        visit.See(Who("woman dress blue none shoes 1", "walking", "walk across the wooden bridge"));
        visit.See(Who("person jacket blue none shoes 1", "walking"));
        visit.See();
        visit.See();

        var told = visit.Tell(Who("man jacket red none shoes 1", "standing", "stands by metal gate", spot: "right"));
        var first = visit.Last.People.Single();
        visit.See(Who("person jacket red none shoes 1", "standing"));
        var second = visit.Last.People.Single();

        Assert.Multiple(() =>
        {
            Assert.That((first.Number, second.Number), Is.EqualTo((2, 2)));
            Assert.That(told, Is.Not.Empty.And.Not.Contain("back").And.Not.Contain("think"));
            Assert.That(visit.Story, Does.Not.Contain("looks like").And.Not.Contain("back"));
        });
    }

    /// <summary>
    /// One photo with nobody is too little to say that she has gone, and enough to know that red isn't her. Whoever
    /// came stays one person while red turns orange and back.
    /// </summary>
    [Test]
    public void RedAfterOnePhotoWithNobody_IsSomebodyNew()
    {
        var visit = new PlayedVisit();
        visit.See(Who("woman jacket blue cannot_tell cannot_tell ?", "standing", spot: "left"));
        visit.See(Who("woman jacket blue none shoes 1", "standing"));
        visit.See();

        string[] told =
        [
            .. new[] { "red none boots", "orange none boots", "orange none boots", "red cannot_tell cannot_tell" }
                .Select(looks => visit.Tell(Who($"woman jacket {looks} 1", "standing", "stands by fence")))
        ];

        Assert.That(visit.Last.People.Single().Number, Is.EqualTo(2));
        Assert.That(told[0], Does.StartWith("Somebody else, in a red jacket, is standing"));
        Assert.That(string.Concat(told[1..]), Does.Not.Contain("omebody else"));
    }

    /// <summary>
    /// With no such photo in between she may have taken a jacket off, so that it may be somebody else is told at once,
    /// and only once.
    /// </summary>
    [Test]
    public void RedRightAfterBlue_IsToldAsADoubt()
    {
        var visit = new PlayedVisit();
        visit.See(Who("woman jacket blue none shoes ?", "standing"));

        var first = visit.Tell(Who("woman jacket red none shoes 1", "standing"));
        var second = visit.Tell(Who("woman jacket red none shoes 1", "standing"));

        Assert.That(first, Does.Contain("red jacket").And.Contain("somebody else"));
        Assert.That(second, Is.Empty);
    }

    /// <summary>
    /// Alone in two photos in a row, in one garment whose red turns orange, she is the same one, whatever the reader
    /// says of it. Nothing is told and nothing is in doubt.
    /// </summary>
    [TestCase("else", "1")]
    [TestCase("else", "else")]
    [TestCase("?", "2")]
    public void AloneInTheSameJacket_SheIsNobodyElse(string like, string after)
    {
        var visit = AfterHer();
        visit.Tell(Who("woman jacket red none ? 1".Replace("?", "cannot_tell"), "cannot_tell", "stands by fence"));

        var told = visit.Tell(Who($"person jacket orange none shoes {like}", "standing", "stands near fence"));
        var named = visit.Last.People.Single();
        var next = visit.Tell(Who($"person jacket red none shoes {after}", "standing", "stands near fence"));

        Assert.That((named.Number, told, next), Is.EqualTo(((int?)2, "", "")));
        Assert.That(visit.Last.People.Single().Number, Is.EqualTo(2));
    }

    /// <summary>
    /// Alone in every photo, in a blue jacket that is read as a blue shirt, they are the same one, however often the
    /// reader says that it is somebody else.
    /// </summary>
    [TestCase(1)]
    [TestCase(2)]
    public void AloneInAnotherGarmentOfTheirColour_TheyAreNobodyElse(int photos)
    {
        var visit = new PlayedVisit();
        visit.Tell(Who(BlueJacket, "standing"));

        var told = "";
        for (var photo = 0; photo < photos; photo++)
            told += visit.Tell(Who("person shirt blue none shoes else", "standing"));

        Assert.That((visit.Last.People.Single().Number, told), Is.EqualTo(((int?)1, "")));
    }

    /// <summary>
    /// A known limit: another man may take his place between two photos, in another garment of the same colour. With no
    /// photo of nobody in between he is taken for the first one, though the reader says that it is somebody else.
    /// </summary>
    [Test]
    public void KnownLimit_AnotherManInTheSameColour_IsTakenForTheFirst()
    {
        var visit = new PlayedVisit();
        visit.Tell(Who("man hoodie black none boots ?", "standing"));

        var told = visit.Tell(Who("man coat black none boots else", "standing"));

        Assert.That((visit.Last.People.Single().Number, told), Is.EqualTo(((int?)1, "")));
    }

    /// <summary>
    /// One still picture, read again and again: a blue dress and boots, then a blue shirt, and then shoes too. The same
    /// colour under another word is a reading that wavers, so it is the same person and no line.
    /// </summary>
    [TestCase("woman dress blue none boots ?", "woman shirt blue none boots 1", "woman shirt blue none shoes 1")]
    [TestCase("woman dress blue none boots ?", "woman shirt blue none shoes 1", "person jacket blue none shoes ?")]
    public void ADressThatTurnsIntoAShirtOfItsColour_IsNoLine(string first, string second, string third)
    {
        var visit = new PlayedVisit();
        visit.Tell(Who(first, "walking", "walk along the path"));

        var told = visit.Tell(Who(second, "walking", "walk along the path"));
        told += visit.Tell(Who(third, "walking", "walk along the path"));

        Assert.That((told, visit.Last.People.Single().Number), Is.EqualTo(("", (int?)1)));
        Assert.That(visit.Story, Does.Not.Contain("somebody else").And.Not.Contain("now, not"));
    }

    /// <summary>Another colour under another word is told, or a second visitor would be missed.</summary>
    [Test]
    public void AnotherColourToo_IsToldAsADoubt()
    {
        var visit = new PlayedVisit();
        visit.Tell(Who("woman dress blue none boots ?", "walking"));

        var told = visit.Tell(Who("woman shirt red none shoes 1", "walking"));

        Assert.That(told, Does.Contain("red shirt").And.Contain("somebody else"));
    }

    /// <summary>
    /// Another person beside them, a photo without them, another garment in another colour, or a colour that is plainly
    /// another leaves open who it is, when the reader says that it is somebody else.
    /// </summary>
    [TestCase("person jacket orange none shoes else", true, false)]
    [TestCase("person jacket orange none shoes else", false, true)]
    [TestCase("person coat orange none shoes else", false, false)]
    [TestCase("person jacket green none shoes else", false, false)]
    [TestCase("person jacket cannot_tell beanie shoes else", false, false)]
    [TestCase("person shirt red none shoes else", false, false, BlueJacket)]
    [TestCase("person shirt blue none shoes else", true, false, BlueJacket)]
    [TestCase("person shirt blue none shoes else", false, true, BlueJacket)]
    public void WhereItMayBeAnother_TheDoubtStays(string looks, bool hasCompany, bool wasMissed,
        string before = "woman jacket red none shoes ?")
    {
        object[] beside = hasCompany ? [Who("man hoodie black none boots 2", "standing", spot: "right")] : [];
        var visit = new PlayedVisit();
        visit.See([Who(before, "standing"), .. beside]);
        if (wasMissed) visit.See();

        visit.See([Who(looks, "standing"), .. beside]);

        Assert.That(visit.Last.People[0].Number, Is.Null);
    }

    /// <summary>
    /// In the same garment only colours that no light turns into each other tell two people apart. All others stay a
    /// doubt.
    /// </summary>
    [TestCase("blue", "red", 2)]
    [TestCase("red", "blue", 2)]
    [TestCase("green", "red", 2)]
    [TestCase("black", "white", 2)]
    [TestCase("yellow", "blue", 2)]
    [TestCase("red", "orange", 1)]
    [TestCase("red", "pink", 1)]
    [TestCase("red", "black", 1)]
    [TestCase("blue", "black", 1)]
    [TestCase("blue", "green", 1)]
    [TestCase("blue", "purple", 1)]
    [TestCase("white", "grey", 1)]
    [TestCase("white", "yellow", 1)]
    [TestCase("blue", "mixed", 1)]
    [TestCase("cannot_tell", "red", 1)]
    public void InTheSameJacket_OnlyPlainColoursTellThemApart(string before, string now, int number)
    {
        var visit = new PlayedVisit();
        visit.See(Who($"man jacket {before} none shoes ?", "standing"));
        visit.See();
        visit.See();

        visit.See(Who($"man jacket {now} none shoes 1", "standing"));

        Assert.That(visit.Last.People.Single().Number, Is.EqualTo(number));
    }

    /// <summary>A garment alone may be read wrong, and what can't be told proves nothing.</summary>
    [TestCase("woman jacket red none shoes 1", 2)]
    [TestCase("woman coat orange none shoes 1", 2)]
    [TestCase("woman shirt red none shoes 1", 2)]
    [TestCase("woman hoodie red none shoes 1", 2)]
    [TestCase("woman jacket blue none shoes 1", 1)]
    [TestCase("woman jacket grey none shoes 1", 1)]
    [TestCase("woman jacket cannot_tell none shoes 1", 1)]
    [TestCase("woman cannot_tell red none shoes 1", 1)]
    public void AnotherGarmentAlone_IsNobodyElse(string looks, int number)
    {
        var visit = AfterHer();

        visit.See(Who(looks, "standing"));

        Assert.That(visit.Last.People.Single().Number, Is.EqualTo(number));
    }

    /// <summary>A visit in which a woman in a blue shirt came and went.</summary>
    private static PlayedVisit AfterHer()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Her, "walking"));
        visit.See();
        visit.See();
        return visit;
    }
}
