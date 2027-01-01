using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Keeping.Passing;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Passing;

/// <summary>How often somebody passed, and which way, by what was found on the photos alone.</summary>
public sealed class PassesTests
{
    private static readonly DateTimeOffset Began = new(2026, 12, 30, 18, 0, 0, TimeSpan.Zero);

    /// <summary>A pass ends after more than five seconds with nobody found, and never at five.</summary>
    [TestCase(5, 1)]
    [TestCase(5.5, 2)]
    public void APass_EndsAfterFiveSeconds(double gap, int passes) =>
        Assert.That(Passes.Count([At(0, 0.2), At(1, 0.4), At(1 + gap, 0.6)]), Has.Count.EqualTo(passes));

    /// <summary>Which way each went, and who turned round is one pass that came back.</summary>
    [TestCase("0.9,0.5,0.1", PassWay.ToTheLeft)]
    [TestCase("0.1,0.5,0.9", PassWay.ToTheRight)]
    [TestCase("0.9,0.4,0.1,0.5,0.95", PassWay.LeftAndBack)]
    [TestCase("0.1,0.8,0.15", PassWay.RightAndBack)]
    [TestCase("0.5,0.52,0.49", PassWay.Neither)]
    [TestCase("0.16,0.1,0.04", PassWay.ToTheLeft)]
    [TestCase("0.9,0.1,0.14", PassWay.ToTheLeft)]
    [TestCase("0.9", PassWay.NotKnown)]
    public void TheWay_IsTold(string middles, PassWay way)
    {
        var photos = middles.Split(',').Select((middle, at) =>
            At(at, double.Parse(middle, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.That(Passes.Count([.. photos])!.Single().Way, Is.EqualTo(way));
    }

    /// <summary>A faint second box is nobody, two sure ones are two, and then nobody says which way.</summary>
    [TestCase(0.41, 1, PassWay.ToTheRight)]
    [TestCase(0.8, 2, PassWay.NotKnown)]
    public void ASecondBox_CountsWhenItIsSure(double sure, int people, PassWay way)
    {
        var pass = Passes.Count([At(0, 0.1), At(0.5, 0.3, (0.7, sure)), At(1, 0.5)])!.Single();

        Assert.That((pass.MostAtOnce, pass.Way), Is.EqualTo((people, way)));
    }

    /// <summary>Photos in any order, one of them kept twice, an animal and photos with nobody change nothing.</summary>
    [Test]
    public void OnlyPeople_Count()
    {
        var dog = new KeptFind("dog", 0.9, new KeptBox(0.4, 0.4, 0.2, 0.2));
        var photos = new[] { At(2, 0.5), At(0, 0.1), At(2, 0.5), Shot(1, []), Shot(30, [dog]), Shot(60, null) };

        var pass = Passes.Count(photos)!.Single();

        Assert.That((pass.From, pass.Until), Is.EqualTo((Began, Began.AddSeconds(2))));
    }

    /// <summary>Where nothing looked for people nobody can say how often. Where it found none it was never.</summary>
    [Test]
    public void WithNoFinder_NobodyCanSay()
    {
        Assert.That(Passes.Count([Shot(0, null)]), Is.Null);
        Assert.That(Passes.Count([Shot(0, [])]), Is.Empty);
    }

    private static KeptPhoto At(double seconds, double middle, params (double Middle, double Sure)[] others) =>
        Shot(seconds, [.. others.Prepend((middle, 0.9)).Select(one =>
            new KeptFind("person", one.Item2, new KeptBox(one.Item1 - 0.02, 0.4, 0.04, 0.3)))]);

    private static KeptPhoto Shot(double seconds, KeptFind[]? found) =>
        new("photo-1.jpg", Began.AddSeconds(seconds), AskedFor: false, []) { Found = found };
}
