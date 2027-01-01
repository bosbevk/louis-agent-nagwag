using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Photos.Keeping.Finding;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding.Brief;

/// <summary>What happened on a day, in a few words that are in order by themselves.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class EventsInShortTests : IDisposable
{
    private readonly WrittenEvents _written = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 31, 20, 0, 0, TimeSpan.Zero));

    /// <summary>The person's clock is two hours ahead of UTC, as the events' are.</summary>
    public EventsInShortTests() => _clock.SetLocalTimeZone(
        TimeZoneInfo.CreateCustomTimeZone("two", TimeSpan.FromHours(2), "two", "two"));

    /// <inheritdoc />
    public void Dispose() => _written.Dispose();

    /// <summary>A few events come in the order they happened, each with who and what came.</summary>
    [Test]
    public async Task FewEvents_AreToldInOrder()
    {
        _written.PlantVisit("15-33-57", (0, [Wearing("grey", "jacket") with { Kind = "person" }]));
        _written.PlantVisit("13-45-28", (0, [Wearing("orange", "jacket"), Wearing("blue", "cannot_tell")]));
        _written.PlantThings("14-31-12", (["grey sedan"], null, null));
        _written.PlantVisit("14-54-53", (0, []));

        Assert.That(await TellAsync("today"), Is.EqualTo(
            "At 13:45 a man in an orange jacket and a man in blue. At 14:31 a car. At 14:54 nobody that I saw. " +
            "At 15:33 a person in a grey jacket."));
    }

    /// <summary>More than fit leaves out the oldest and says how many, and never the newest.</summary>
    [Test]
    public async Task ManyEvents_KeepTheNewest_AndSayHowManyMore()
    {
        string[] times = ["15-33-57", "13-45-28", "14-08-08", "15-29-00", "14-31-12", "13-55-16", "15-02-08"];
        foreach (var time in times)
            _written.PlantVisit(time, (0, [Wearing("blue", "shirt"), Wearing("red", "jacket")]));
        _written.Plant("2026-12-31", "12-00-00", "not an index");

        var told = await TellAsync("today");

        const string both = "a man in a blue shirt and a man in a red jacket.";
        Assert.That(told, Is.EqualTo($"The newest: At 15:29 {both} At 15:33 {both} Before those came 5 more. " +
                                     "I couldn't read 1 more."));
        Assert.That(told.Split(' '), Has.Length.LessThan(50));
    }

    /// <summary>An earlier day is named, and somebody who is only called a person once is still a man.</summary>
    [Test]
    public async Task AnEarlierDay_IsNamed()
    {
        var man = Wearing("blue", "shirt") with { Name = "man 1" };
        _written.PlantVisit("21-05-00", (0, [man with { Kind = "person", Clothing = "cannot_tell" }]), (5, [man]),
            (9, [Wearing("red", "coat", mayBeAnimal: true), Wearing("green", "coat"), Wearing("white", "dress")]));
        _clock.Advance(TimeSpan.FromDays(1));

        Assert.That(await TellAsync("yesterday"), Is.EqualTo(
            "At 31 December 21:05 a man in a blue shirt, maybe a man in a red coat, a man in a green coat " +
            "and 1 more."));
    }

    /// <summary>Whoever looks for one thing gets no such line, since it would seem to be all there is.</summary>
    [Test]
    public async Task ASearchForWords_HasNoShortLine()
    {
        _written.PlantVisit("15-33-57", (0, [Wearing("blue", "shirt")]));

        Assert.That(await TellAsync("today", "blue shirt"), Is.Empty);
    }

    private async Task<string> TellAsync(string day, params string[] words)
    {
        IKeptEvents events = new KeptEvents(_written.Root, _clock);
        return InShort.ReadFrom(await new EventTools(() => events) { Clock = _clock }.FindEvents(day, words: words));
    }

    private static KeptPerson Wearing(string colour, string clothing, bool mayBeAnimal = false) =>
        WrittenEvents.Wearing(colour, clothing, mayBeAnimal);
}
