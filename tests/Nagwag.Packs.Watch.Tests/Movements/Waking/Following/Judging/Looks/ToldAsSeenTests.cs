using Nagwag.Devices.Contract.Camera.Pictures;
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

        await rig.LookToTheEndAsync();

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

        await rig.LookToTheEndAsync();

        Assert.That(rig.Follow.Steps, Is.EqualTo(new[]
        {
            "I see 1 person, maybe 2. One is sitting on the left, and one is sitting and reading, on the right."
        }));
        Assert.That(rig.Follow.Rig.Told[0] is { IsUnsure: true, Asks: true }, Is.True);
        var read = rig.Follow.Rig.Calls[^1].Looked!.ToString();
        Assert.That(read, Does.Contain("1 person, maybe 1 more.").And.Contain("\"certainty\":\"maybe\"")
            .And.Contain("black dress"));
        Assert.That(rig.Follow.Rig.Findings.Select(finding => finding.Words).Take(2),
            Is.EqualTo(new[] { "1 person, 87% sure", "1 person · a person on a road" }));
    }

    /// <summary>
    /// The description lists the same one twice, word for word. That is no second person while the finder and the short
    /// answer have one, and it stays a doubt when either of them has two.
    /// </summary>
    [TestCase(1, 1, "")]
    [TestCase(2, 1, "I see 1 person, maybe 2.")]
    [TestCase(1, 2, "I see 1 person, maybe 2.")]
    public async Task TheSamePersonListedTwice_IsNoSecondOne(int found, int counted, string doubt)
    {
        var second = JudgeRig.Person with { Area = new ViewArea(0.7, 0.3, 0.2, 0.6) };
        await using var rig = new JudgeRig(null, [.. new[] { JudgeRig.Person, second }.Take(found)]);
        rig.Follow.Show(FollowRig.TwoAlike());
        rig.Follow.ShowCount(counted);

        await rig.LookToTheEndAsync();

        var said = string.Join(' ', rig.Follow.Steps);
        Assert.That(said, doubt.Length == 0 ? Does.Not.Contain("maybe") : Does.Contain(doubt));
        Assert.That(rig.Follow.Rig.Findings[^1].Words,
            Does.StartWith(doubt.Length == 0 ? "1 person" : "2 people"));
    }

    /// <summary>
    /// With no answer of the finder in time, the description lists one person twice, in two kinds of clothes, at the
    /// same place and doing the same. While the short answer counts one, the person reads of one, with their clothes.
    /// </summary>
    [TestCase(1, "walks")]
    [TestCase(2, "walks")]
    [TestCase(1, "waits")]
    public async Task OnePersonInTwoKindsOfClothes_IsOneWhileTheFinderIsSilent(int counted, string second)
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.Failure = new InvalidOperationException("still starting");
        rig.Follow.Show(FollowRig.OneDressedTwice(second));
        rig.Follow.ShowCount(counted);

        await rig.LookToTheEndAsync();

        var said = string.Join(' ', rig.Follow.Steps);
        var isOne = counted == 1 && second == "walks";
        Assert.That(said, isOne
            ? Is.EqualTo("Somebody in a blue dress is walking on the left.")
            : Does.Contain("2").Or.Contain("Two people"));
    }

    /// <summary>
    /// A first description that only counts somebody leaves a bare count. The next one that has their clothes tells
    /// those, once.
    /// </summary>
    [Test]
    public async Task SomebodyOnlyCounted_IsDescribedOnceTheirClothesAreKnown()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.Failure = new InvalidOperationException("still starting");
        rig.Follow.Show(Counting(1, FollowRig.Nobody));
        rig.Follow.ShowCount(1);
        await rig.LookUntilToldAsync(1);

        rig.Follow.Show(FollowRig.AMan());
        await rig.LookUntilToldAsync(2);
        await rig.Follow.LookAsync();

        Assert.That(rig.Follow.Steps, Is.EqualTo(new[]
        {
            "I count 1 person.", "Somebody in a black hoodie is sitting on the left."
        }));
    }

    /// <summary>
    /// The full description came to nothing, or listed nobody, while the finder was silent. What the short answer says
    /// they wear is told then, and without that the count alone.
    /// </summary>
    [TestCase("A woman in a blue dress stands at a fence", true, "Somebody in a blue dress is there.")]
    [TestCase("A man wearing a red hooded jacket", false, "Somebody in a red jacket is there.")]
    [TestCase("A black hat and a gray coat", true, "Somebody in a grey coat is there.")]
    [TestCase("A man in a red shirt beside a black jacket", true, "I count 1 person.")]
    [TestCase("One person stands in a field between two metal fences", true, "I count 1 person.")]
    [TestCase("A person in a blue and white shirt", true, "I count 1 person.")]
    [TestCase("A woman near a blue car, jacket open", true, "I count 1 person.")]
    public async Task WhatTheShortAnswerSaysTheyWear_IsTold(string what, bool hasFailed, string told)
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.Failure = new InvalidOperationException("still starting");
        rig.Follow.Show(hasFailed ? "no form" : Counting(1, FollowRig.Nobody));
        rig.Follow.ShowCount(1, what);

        await rig.LookUntilToldAsync(1);

        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { told }));
    }

    /// <summary>
    /// The description counts more people than it lists. Those it lists and the short answer say how many there may be,
    /// and its bare count only goes to the log.
    /// </summary>
    [TestCase(1, 2)]
    [TestCase(2, 2)]
    [TestCase(3, 3)]
    public async Task ACountOfMoreThanAreListed_AddsNobody(int counted, int most)
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Follow.Show(Counting(3, FollowRig.TwoPeople()));
        rig.Follow.ShowCount(counted);

        await rig.LookToTheEndAsync();

        Assert.That(string.Join(' ', rig.Follow.Steps), Does.StartWith($"I see 1 person, maybe {most}."));
        Assert.That(rig.Follow.Rig.Log.Lines.Select(line => line.Text),
            Has.One.EndsWith("counts 3 people and lists 2, so its own count is left out."));
    }

    /// <summary>
    /// The bare count stands when the description lists nobody, or when somebody of its list was lost on the way.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ACountWithNoWholeList_DropsNobody(bool losesOne)
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Follow.Show(losesOne
            ? Counting(3, FollowRig.AMan()).Replace("\"persons\":[", "\"persons\":[5,", StringComparison.Ordinal)
            : """{"people":3,"writing_to_you":false,"persons":[],"others":[],"changed":"","cannot_see":""}""");
        rig.Follow.ShowCount(1);

        await rig.LookToTheEndAsync();

        Assert.That(string.Join(' ', rig.Follow.Steps), Does.Contain("maybe 3."));
        Assert.That(rig.Follow.Rig.Log.Lines.Select(line => line.Text), Has.None.Contains("is left out"));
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

    /// <summary>The same description with this count.</summary>
    private static string Counting(int people, string story) =>
        $$"""{"people":{{people}}{{story.Trim()[story.Trim().IndexOf(',', StringComparison.Ordinal)..]}}""";

    private static bool HasWord(string text, string word) => $" {text.ToLowerInvariant()} "
        .Split([' ', '.', ',', ':', '"', '\n', '·', ';']).Contains(word);
}
