using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Looks;

/// <summary>
/// A street full of people, where the person finder and the model never count the same. The person reads one number in
/// one line, whatever either of them or the Manager adds.
/// </summary>
public sealed class JudgedCrowdTests
{
    private const string Eleven = "I see about 11 people, most of them in the middle.";

    /// <summary>
    /// The finder has 14 boxes, four of them faint, and the model counts 11 and lists two. The larger number that one
    /// of them is sure of is told, with an offer of the photo.
    /// </summary>
    [TestCase(10, 4, 11)]
    [TestCase(11, 3, 7)]
    public async Task TheLargerSureNumber_IsTheOnlyOne(int sure, int faint, int counted)
    {
        await using var rig = Street(sure, faint, counted);

        await rig.LookToTheEndAsync();

        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { Eleven }));
        Assert.That(rig.Follow.Rig.Told[0] is { HasPhoto: true, Asks: true }, Is.True);
    }

    /// <summary>The Manager reads the number alone, and its words about each of them are told by nobody.</summary>
    [Test]
    public async Task TheManagersListOfThem_IsNotTold()
    {
        await using var rig = Street(10, 4, 11);
        rig.Follow.End(Finding.SomethingNew, "Man 1 sits on the left. Maybe 14 people are there.");

        await rig.LookToTheEndAsync();

        var said = string.Join(' ', rig.Follow.Rig.Told.Select(news => $"{news.Steps}{news.Said}"));
        Assert.That(said, Is.EqualTo(Eleven));
        Assert.That($"{rig.Follow.Rig.Calls[^1].Looked}",
            Does.Contain("about 11 people").And.Not.Contain("hoodie").And.Not.Contain("maybe"));
    }

    /// <summary>At a look with other news nobody is told who of them may be one of before.</summary>
    [Test]
    public async Task WhoTheyMayBe_IsNotTold()
    {
        await using var rig = Street(10, 4, 11);
        await rig.Follow.LookAsync();
        rig.Follow.Show(FollowRig.TwoPeople().Replace("\"others\":[]",
            """
            "others":[{"kind":"animal","name":"brown dog","match":"another_one","like":null,"spot":"left",
            "box":[0,300,200,500],"colour":"brown","size":"large","does":"stands"}]
            """, StringComparison.Ordinal));
        rig.Follow.End(Finding.SomethingNew, "The dog barks at man 1. The dog barks.");

        await rig.LookToTheEndAsync();

        var told = rig.Follow.Rig.Told.Skip(1).ToList();
        Assert.That(string.Join(' ', told.Select(news => $"{news.Steps}{news.Said}")),
            Does.Contain("dog").And.Not.Contain("man").And.Not.Contain("omebody").And.Not.Contain("people"));
        Assert.That(told.SelectMany(news => news.Doubts?.WithOwnSentence ?? []), Is.Empty);
    }

    /// <summary>With no box near them nobody is sure, so a model's crowd stays a maybe.</summary>
    [Test]
    public async Task ACrowdOnlyTheModelSees_IsAMaybe()
    {
        await using var rig = Street(0, 0, 11);

        await rig.LookUntilToldAsync(1);

        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { "Maybe a person. I'm still looking." }));
    }

    private static JudgeRig Street(int sure, int faint, int counted)
    {
        var rig = new JudgeRig(null,
        [
            .. Enumerable.Range(0, sure + faint).Select(at => new SpottedBox(SpottedKind.Person,
                new ViewArea(0.35 + (0.02 * at), 0.3, 0.04, 0.4), at < sure ? 0.8 : 0.4))
        ]);
        rig.Follow.Show(FollowRig.TwoPeople());
        rig.Follow.ShowCount(counted, "people on a street");
        return rig;
    }
}
