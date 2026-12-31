using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Looks;

/// <summary>
/// What the person and the Manager read of a photo is what is in that photo. The short question, asked alone, says with
/// the finder whether anybody is there, and the full description never adds somebody of its own.
/// </summary>
public sealed class ToldAsSeenTests
{
    private const string ADog =
        """
        "others":[{"kind":"animal","name":"brown dog","match":"another_one","like":null,"spot":"left",
        "box":[0,300,200,500],"colour":"brown","size":"large","does":"stands"}]
        """;

    /// <summary>What gives an invented man away, wherever it would stand.</summary>
    private static readonly string[] OfTheMan = ["man", "hoodie", "black", "sitting", "person 1", "types"];

    /// <summary>
    /// The full description tells of a man, and the short answer and the finder of nobody. The dog beside him is told,
    /// and he isn't, by the program, a helper's line or the Manager.
    /// </summary>
    [Test]
    public async Task AnInventedMan_IsReadNowhere()
    {
        await using var rig = new JudgeRig();
        rig.Follow.Show(FollowRig.AMan().Replace("\"others\":[]", ADog, StringComparison.Ordinal));
        rig.Follow.ShowCount(0, "an empty street");
        rig.Follow.End(Finding.SomethingNew, "Man 1 is back in a black hoodie. A brown dog stands on the left.");

        await rig.Follow.LookAsync("told");

        var watch = rig.Follow.Rig;
        string[] read =
        [
            .. watch.Told.Select(news => $"{news.Said} {news.Steps} {news.InFull}"),
            .. watch.Findings.Select(finding => finding.Words), .. watch.Calls.Select(call => $"{call.Looked}")
        ];
        Assert.That(read, Has.Some.Contains("brown dog"));
        Assert.Multiple(() =>
        {
            foreach (var word in OfTheMan)
                Assert.That(read, Has.None.Matches<string>(text => HasWord(text, word)), word);
        });
        Assert.That(watch.Told, Has.All.Matches<AwakeNews>(
            news => news.Sees is null && news.Names is null));
    }

    /// <summary>In an empty street nobody says a word but the helpers, whatever the Manager makes of it.</summary>
    [Test]
    public async Task InAnEmptyStreet_NoAnswerIsTold()
    {
        await using var rig = new JudgeRig();
        rig.Follow.ShowCount(0, "an empty street");
        rig.Follow.End(Finding.SomethingNew, "The street is empty.");

        await rig.Follow.LookAsync();

        Assert.That(rig.Follow.Rig.Told, Is.Empty);
        Assert.That(rig.Follow.Rig.Findings.Select(finding => finding.Sees),
            Is.EqualTo(new[] { HelperSight.Nobody, HelperSight.Nobody }));
    }

    /// <summary>
    /// Two people stand close together, the finder has one box, and only the description counts both. The second is a
    /// doubt for the person and the Manager, and is lost to neither.
    /// </summary>
    [Test]
    public async Task ASecondPersonOnlyOneSourceSaw_IsADoubt()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Follow.Show(FollowRig.TwoPeople());
        rig.Follow.ShowCount(1, "a person on a road");

        await rig.LookUntilToldAsync(2);

        Assert.That(rig.Follow.Steps, Has.Some.EqualTo("I see 1 person, maybe 2."));
        Assert.That(rig.Follow.Steps, Has.None.Contains("2 is there"), "the maybe one got a number");
        var read = rig.Follow.Rig.Calls[^1].Looked!.ToString();
        Assert.That(read, Does.Contain("Sure: 1 person. There may be more, up to 2")
            .And.Contain("Not sure, maybe another person: woman, black dress"));
        Assert.That(rig.Follow.Rig.Findings.Select(finding => finding.Words).Take(2),
            Is.EqualTo(new[] { "1 person, 87% sure", "1 person · a person on a road" }));
    }

    /// <summary>On a maybe no clothes, posture or deed of the description reach anybody.</summary>
    [Test]
    public async Task OnAMaybe_TheDescriptionOfThemIsLeftOut()
    {
        await using var rig = new JudgeRig();
        rig.Follow.Show(FollowRig.AMan());
        rig.Follow.ShowCount(1, "a man in a hoodie");
        rig.Follow.End(Finding.SomethingNew, "A man in a black hoodie sits there.");

        await rig.LookUntilToldAsync(1);

        Assert.That(rig.Verdicts.Single().Verdict, Is.EqualTo(PersonVerdict.Maybe));
        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { "Maybe a person. I'm still looking." }));
        Assert.That(rig.Follow.Rig.Told, Has.None.Matches<AwakeNews>(
            news => news.Said is not null));
        Assert.That(rig.Follow.Rig.Findings[^1].Words, Is.EqualTo("1 person"));
    }

    /// <summary>A description nobody can use leaves what the short answer and the finder know.</summary>
    [Test]
    public async Task AnUnusableDescription_StillTellsWhoIsThere()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Follow.Show("not the form");
        rig.Follow.ShowCount(1, "a person on a road");

        await rig.Follow.LookAsync();

        Assert.That(rig.Verdicts.Single().Verdict, Is.EqualTo(PersonVerdict.Person));
        Assert.That(rig.Follow.Rig.Told, Has.None.Matches<AwakeNews>(
            news => news.Why is not null), "the answer didn't come through");
        Assert.That(rig.Follow.Rig.Told, Is.Not.Empty);
    }

    /// <summary>A photo that is too dark is told as that and never as nobody.</summary>
    [Test]
    public async Task ADarkPhoto_IsNotNobody()
    {
        await using var rig = new JudgeRig();
        rig.Follow.Show(FollowRig.TooDark);

        await rig.Follow.LookAsync();

        Assert.That(rig.Follow.Rig.Findings[^1].Words, Is.EqualTo("too dark to tell"));
        Assert.That(rig.Follow.Rig.Findings[^1].Sees, Is.EqualTo(HelperSight.CannotTell));
        Assert.That(rig.Verdicts.Single().Verdict, Is.Not.EqualTo(PersonVerdict.Nobody));
    }

    /// <summary>The short question goes out without the story, and both are about the same photo.</summary>
    [Test]
    public async Task TheShortQuestion_KnowsNothingOfBefore()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Follow.Show(FollowRig.AMan());
        await rig.Follow.LookAsync();
        await rig.Follow.LookAsync();

        var short2 = rig.Follow.Reader.Asks.Last(ask => ask.IsACount);
        var full = rig.Follow.Reader.Asks.Last(ask => !ask.IsACount);
        Assert.That(short2.Words(), Does.Not.Contain("hoodie").And.Not.Contain("man 1"));
        Assert.That(full.Words(), Does.Contain("hoodie"));
        Assert.That(full.Shown(), Has.Some.EqualTo(short2.Shown()[1]), "another photo");
    }

    private static bool HasWord(string text, string word) => $" {text.ToLowerInvariant()} "
        .Split([' ', '.', ',', ':', '"', '\n', '·', ';']).Contains(word);
}
