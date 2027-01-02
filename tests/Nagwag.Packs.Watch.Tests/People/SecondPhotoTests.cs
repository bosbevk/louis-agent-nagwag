using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.People.Telling;

namespace Nagwag.Packs.Watch.Tests.People;

/// <summary>
/// Somebody the reader says is nobody on its list. One picture alone may be wrong, so they have no number until a
/// second one in a row says the same.
/// </summary>
public sealed class SecondPhotoTests
{
    private const string Him = "man hoodie black none boots nothing";
    private const string Her = "woman shirt red cap sandals nothing";
    private const string Poor = "person cannot_tell cannot_tell cannot_tell cannot_tell cannot_tell ?";

    /// <summary>
    /// Man 1 is out of one picture, and in the next the reader takes him for somebody else, beside woman 2. What the
    /// pictures after it say decides who he is; none of them shows him where there is only a dash.
    /// </summary>
    [TestCase("man 1?", "1")]
    [TestCase("man 1?", "?")]
    [TestCase("man 3", "else")]
    [TestCase("man ?, man 1?", "poor", "1")]
    [TestCase("man ?, man 3", "poor", "else")]
    [TestCase(", man ?", "-", "else")]
    public void ASecondPicture_Decides(string after, params string[] readings)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Descriptions.Show(people, $"{Him} ?", $"{Her} ?");
        Descriptions.Show(people, $"{Her} 2");

        var first = LabelOfHim(people, "else");
        var labels = readings.Select(reading => LabelOfHim(people, reading)).ToList();

        Assert.That((first, string.Join(", ", labels)), Is.EqualTo(("man ?", after)));
    }

    /// <summary>
    /// Other shoes, a hat and a bag don't make him new after one picture, and once he was in doubt, a reader that can't
    /// tell leaves him man 1. Another top, in its garment and its colour, makes him new at once.
    /// </summary>
    [TestCase("man hoodie green beanie shoes bag", "man ?", "man 1?")]
    [TestCase("man overall green beanie shoes bag", "man 3", "man 3?")]
    public void InOtherClothes_HeWaits_UnlessHisTopIsAnother(string other, params string[] expected)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Descriptions.Show(people, $"{Him} ?", $"{Her} ?");
        Descriptions.Show(people, $"{Her} 2");

        var labels = new[] { "else", "?" }
            .Select(match => Descriptions.TellDoubt(Descriptions.Show(people, $"{other} {match}", $"{Her} 2")[0]));

        Assert.That(labels, Is.EqualTo(expected));
    }

    /// <summary>
    /// A woman where only man 1 is missing waits as well, since that word may be read wrong. But nobody is told that
    /// she may be a man: neither the person nor the watchman.
    /// </summary>
    [TestCase("woman", null, "a woman with no number yet, who may have been here before or be somebody new")]
    [TestCase("person", "man 1", "a person with no number yet, who may be man 1 or somebody new")]
    public void AWoman_IsNeverSaidToBeMan1(string word, string? mayBe, string heard)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Descriptions.Show(people, $"{Him} ?", $"{Her} ?");

        var seen = Descriptions.Show(people, $"{Him.Replace("man", word)} else", $"{Her} 2");

        Assert.That((seen[0].Number, seen[0].TellName(), seen[0].MayBe), Is.EqualTo(((int?)null, word, mayBe)));
        Assert.That(PeopleWords.Tell(seen).Single(), Does.Contain(heard));
    }

    /// <summary>Of two strangers where only one can be man 1, the one who looks most like him waits.</summary>
    [Test]
    public void MorePeopleThanMayBeThem_HaveANumberAtOnce()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Descriptions.Show(people, $"{Him} ?", $"{Her} ?");

        var three = Descriptions.Show(people, $"{Him} else", "man coat green cap shoes bag else", $"{Her} 2");

        Assert.That(three.Select(Descriptions.TellDoubt), Is.EqualTo(new[] { "man ?", "man 3", "woman 2" }));
    }

    /// <summary>What he is called in a picture that shows him so, beside woman 2; nothing when it doesn't.</summary>
    private static string LabelOfHim(PeopleInThisChat people, string reading)
    {
        string[] his = reading switch { "-" => [], "poor" => [Poor], _ => [$"{Him} {reading}"] };
        var seen = Descriptions.Show(people, [.. his, $"{Her} 2"]);
        return seen.Count > 1 ? Descriptions.TellDoubt(seen[0]) : "";
    }
}
