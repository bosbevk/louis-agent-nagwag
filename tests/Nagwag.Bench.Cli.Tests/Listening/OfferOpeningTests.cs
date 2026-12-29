using Nagwag.Bench.Cli.Listening;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Bench.Cli.Tests.Listening;

/// <summary>The one line the program says when it opens the photo of an offer the person said yes to.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class OfferOpeningTests
{
    private static readonly ShownOffer Offer =
        new(Guid.NewGuid(), new DateTimeOffset(2027, 1, 10, 9, 3, 0, TimeSpan.Zero));

    private readonly List<string> _said = [];
    private readonly List<Guid> _noted = [];

    /// <summary>
    /// One that opens is said in one line with its offer's time, and the AI is to hear which one it was. One that
    /// didn't open, or was let go, is said and never noted as opened.
    /// </summary>
    [TestCase(ShownPhoto.Shown, "Here it is, from 09:03.", true)]
    [TestCase(ShownPhoto.WithNobodyMarked, "Here it is, from 09:03. I couldn't point at them on the photo.", true)]
    [TestCase(ShownPhoto.WithNoBox, "Here it is, from 09:03. I couldn't point at anybody on the photo.", true)]
    [TestCase(ShownPhoto.NotShown, "I couldn't open that photo here.", false)]
    [TestCase(null, "I don't keep that photo any more, so I can't open it.", false)]
    public async Task ThePerson_HearsInOneLineHowItWent(ShownPhoto? how, string line, bool isNoted)
    {
        var opening = new OfferOpening(
            (_, _) => Task.FromResult(how is { } shown ? new OpenedPhoto(shown) : null),
            _said.Add, _noted.Add, new NineOClock());

        await opening.OpenAsync(Offer, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(_said, Is.EqualTo((string[])[line]));
            Assert.That(_noted, Is.EqualTo(isNoted ? (Guid[])[Offer.Photo] : []));
        });
    }

    /// <summary>Whatever goes wrong while it opens, the person hears that it didn't open.</summary>
    [Test]
    public async Task AFault_IsSaidAsNotOpened()
    {
        var opening = new OfferOpening((_, _) => Task.FromException<OpenedPhoto?>(new IOException()),
            _said.Add, _noted.Add, new NineOClock());

        await opening.OpenAsync(Offer, CancellationToken.None);

        Assert.That(_said, Is.EqualTo((string[])["I couldn't open that photo here."]));
    }

    /// <summary>A little after nine in the morning, in a place whose time is UTC.</summary>
    private sealed class NineOClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2027, 1, 10, 9, 5, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
