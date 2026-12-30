using Nagwag.Packs.Watch.Movements.Waking.Turns;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following;

/// <summary>
/// Whether a line asks the person if they want to see its photo: once in a visit, and again when a person came.
/// </summary>
public sealed class FollowedOfferTests
{
    private const string Told = "it told the person";

    [Test]
    public async Task TenLinesWithNothingSpecial_AskOnce()
    {
        await using var visit = new FollowRig(wordsWithin: 6);
        string[] deeds =
            ["types", "reads", "drinks", "eats", "writes", "phones", "sleeps", "waves", "stretches", "laughs"];

        foreach (var (at, deed) in deeds.Index())
        {
            visit.Show(FollowRig.AMan(deed, like: at == 0 ? null : 1));
            visit.End(Finding.SomethingNew, $"Man 1 {deed}.");
            await visit.LookAsync(Told);
        }

        Assert.That(visit.Rig.Told.Select(news => (news.HasPhoto, news.Asks)).ToArray(),
            Is.EqualTo(deeds.Select((_, at) => (true, at == 0)).ToArray()));
    }

    [TestCase("types", "", true, true)]
    [TestCase("reads", "", false, false)]
    [TestCase("drinks", "cup", false, false)]
    public async Task APersonWhoCame_IsAskedAboutAgain(string does, string holds, bool isJoined, bool isAsked)
    {
        await using var visit = new FollowRig(wordsWithin: 6);
        visit.Show(FollowRig.AMan());
        visit.End(Finding.SomethingNew, "Man 1 types.");
        await visit.LookAsync(Told);
        var before = visit.Rig.Told.Count;

        visit.Show(isJoined ? FollowRig.TwoMen() : FollowRig.AMan(does, like: 1, holds: holds));
        visit.End(Finding.SomethingNew, "Look at him now.");
        await visit.LookAsync(Told);

        var after = visit.Rig.Told.Skip(before).ToList();
        Assert.That((after.Count > 0, after.Count(news => news.Asks)), Is.EqualTo((true, isAsked ? 1 : 0)));
    }

    /// <summary>Whoever the first word named was asked about with it, so the AI's words don't ask again.</summary>
    [Test]
    public async Task WhoeverTheFirstWordNamed_IsNotAskedAboutTwice()
    {
        var read = new TaskCompletionSource();
        await using var visit = new FollowRig(firstWord: () =>
            Looks.LookRig.Reply("""{"count":1,"who":"man","where":"left","sure":true}"""));
        visit.ShowAfter(read.Task, FollowRig.AMan());
        visit.End(Finding.SomethingNew, "Man 1 sits on the left, typing.");

        visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);
        read.SetResult();
        await visit.UntilEndedAsync(Told, 1);

        Assert.That(visit.Rig.Told.Select(news => news.Asks).ToArray(), Is.EqualTo((bool[])[true, false]));
    }
}
