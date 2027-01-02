using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Keeping.Telling;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Passing;

/// <summary>What the AI reads of how often somebody passed, in the person's own time.</summary>
public sealed class PassWordsTests
{
    private static readonly DateTimeOffset Began = new(2026, 12, 30, 18, 0, 0, TimeSpan.Zero);

    /// <summary>The program gives the number, each time and each way, never that they were different people.</summary>
    [Test]
    public void EachPass_HasItsTimeAndItsWay() =>
        Assert.That(Tell((0, 0.9), (2, 0.1), (60, 0.5)), Is.EqualTo(
            "Times somebody passed: 2, each ended by more than 5 seconds with nobody found. Never more than 1 at " +
            "once, so whether it was the same person each time can't be told. 1) 20:00:00 to 20:00:02, to the left, " +
            "first seen right, last left; 2) 20:01:00 to 20:01:00, which way not seen, first seen middle, " +
            "last middle."));

    /// <summary>Of very many only the newest are told one by one, and the number is that of all.</summary>
    [Test]
    public void OfVeryMany_TheNewestAreTold()
    {
        var told = Tell([.. Enumerable.Range(0, 12).Select(at => (at * 10, 0.5))]);

        Assert.That(told, Does.Contain("passed: 12,").And.Contain(" 3) ").And.Contain("; 12) "));
        Assert.That(told, Does.Not.Contain(" 2) "));
    }

    /// <summary>With nobody found there is no such line.</summary>
    [Test]
    public void WithNobody_NothingIsSaid() => Assert.That(Tell(), Is.Null);

    private static string? Tell(params (int At, double Middle)[] seen)
    {
        var photos = seen.Select(one => new KeptPhoto("photo-1.jpg", Began.AddSeconds(one.At), AskedFor: false, [])
        {
            Found = [new KeptFind("person", 0.9, new KeptBox(one.Middle - 0.02, 0.4, 0.04, 0.3))]
        });
        var kept = new KeptEvent(Began, NoticingSensors.Radar, "looker", "manager", [.. photos]);
        var zone = TimeZoneInfo.CreateCustomTimeZone("two", TimeSpan.FromHours(2), "two", "two");
        return new EventWords(kept, zone).TellPasses();
    }
}
