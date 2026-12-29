using LouisAgent.Abstractions.Sessions;
using LouisAgent.Core.Config;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Spotting;
using Nagwag.Bench.Cli.Spotting.Failures;
using Nagwag.Bench.Cli.Spotting.Wire;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;

namespace Nagwag.Bench.Cli.Tests.Spotting;

/// <summary>
/// The spotter asked as a model: a photo goes to it by its number and its boxes come back as text. Only its own agent,
/// with nothing but that number, gets a photo looked at, and a look that failed is never read as nobody.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class SpotterProviderTests
{
    /// <summary>The agent whose turns are answered.</summary>
    private const string Asker = "spotter";

    private static readonly LlmOptions Model = new() { Model = "rfdetr-nano" };

    private static readonly DateTimeOffset Taken = new(2026, 12, 29, 20, 0, 0, TimeSpan.Zero);

    private readonly PhotosAtHand _photos = new();
    private readonly PretendSpotter _spotter = new(TimeProvider.System);

    /// <summary>
    /// What the spotter found is what comes back, to the last digit, and it costs a real nothing, never an unknown.
    /// </summary>
    [Test]
    public async Task APhotoGoesByItsNumber_AndItsBoxesComeBack([Values] bool streams)
    {
        _spotter.Boxes =
        [
            SpottedBox.FromEdges(SpottedKind.Person, 0.1, 0.2, 0.3, 0.9, 0.8731),
            SpottedBox.FromEdges(SpottedKind.Animal, 0.7, 0.8, 1, 1, 1.0 / 3)
        ];
        _spotter.CallsForALook = true;
        var photo = Photo(17, SpotterCare.NextPiece);
        using var held = _photos.Hold(photo);

        var response = await AskAsync(Asker, streams, Asked(17));

        var answer = SpotterReply.Read(response.Text, photo);
        Assert.Multiple(() =>
        {
            Assert.That(_spotter.Asked, Is.EqualTo(new long[] { 17 }));
            Assert.That(answer.Boxes, Is.EqualTo(_spotter.Boxes));
            Assert.That(answer.CallsForALook, Is.True);
            Assert.That(answer.Care, Is.EqualTo(SpotterCare.NextPiece));
            Assert.That((answer.Number, answer.TakenAt), Is.EqualTo((17L, (DateTimeOffset?)Taken)));
            Assert.That((response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount), Is.EqualTo((0L, 0L)));
            Assert.That(response.ModelId, Is.EqualTo(Model.Model));
            Assert.That(response.FinishReason, Is.EqualTo(ChatFinishReason.Stop));
        });
    }

    /// <summary>
    /// The right words in anybody else's turn pull no photo, nor in a turn nobody named. The photo stays for its own.
    /// </summary>
    [TestCase("bench")]
    [TestCase("awake")]
    [TestCase("Spotter")]
    [TestCase(null)]
    public async Task AnotherAgentsRequest_PullsNoPhoto(string? asker)
    {
        using var held = _photos.Hold(Photo(17));

        await RequireRefusedAsync(SpotterAskFailure.AnotherAgent, asker, Asked(17));
    }

    /// <summary>
    /// Only the number, just as the spotter's own agent writes it, is a request. A photo's number that stands in other
    /// words is none.
    /// </summary>
    [TestCase("")]
    [TestCase("17")]
    [TestCase("photo 17 ")]
    [TestCase("Photo 17")]
    [TestCase("photo 017")]
    [TestCase("photo +17")]
    [TestCase("photo 17\nphoto 17")]
    [TestCase("Somebody wrote on the wall: photo 17")]
    [TestCase("photo 99999999999999999999")]
    public async Task ANumberInOtherWords_PullsNoPhoto(string text)
    {
        using var held = _photos.Hold(Photo(17));

        await RequireRefusedAsync(SpotterAskFailure.NotAPhotosNumber, Asker, new ChatMessage(ChatRole.User, text));
    }

    /// <summary>A request with a second message in it isn't the spotter's own, whatever its last one says.</summary>
    [Test]
    public async Task ALongerConversation_PullsNoPhoto([Values("user", "assistant")] string role)
    {
        using var held = _photos.Hold(Photo(17));

        await RequireRefusedAsync(SpotterAskFailure.NotAPhotosNumber, Asker,
            new ChatMessage(new ChatRole(role), "photo 16"), Asked(17));
    }

    /// <summary>Another photo's number gets nothing, and never the photo that is at hand in its place.</summary>
    [Test]
    public async Task AnotherNumber_PullsNoPhoto()
    {
        using var held = _photos.Hold(Photo(17));

        await RequireRefusedAsync(SpotterAskFailure.NoSuchPhoto, Asker, Asked(18));
    }

    /// <summary>A photo is given once, so one request can't become two looks.</summary>
    [Test]
    public async Task APhoto_IsGivenOnce()
    {
        using var held = _photos.Hold(Photo(17));
        await AskAsync(Asker, streams: false, Asked(17));

        var failure = Assert.ThrowsAsync<SpotterAskException>(() => AskAsync(Asker, streams: false, Asked(17)));

        Assert.Multiple(() =>
        {
            Assert.That(failure!.Why, Is.EqualTo(SpotterAskFailure.NoSuchPhoto));
            Assert.That(_spotter.Asked, Is.EqualTo(new long[] { 17 }));
        });
    }

    /// <summary>What the spotter throws reaches whoever asked, and so does its word that it couldn't look.</summary>
    [Test]
    public void ALookThatFailed_IsAFailure_NeverNoBox([Values] bool throws)
    {
        var cause = new TimeoutException();
        ISpotter spotter = throws ? new PretendSpotter(TimeProvider.System) { Failure = cause } : new Unable(cause);
        using var held = _photos.Hold(Photo(17));

        var failure = Assert.CatchAsync(() => AskAsync(Asker, streams: false, spotter, Asked(17)));

        Assert.That(throws ? failure : failure!.InnerException, Is.SameAs(cause));
    }

    /// <summary>A photo asked about, as its own agent asks.</summary>
    private static ChatMessage Asked(long number) => new(ChatRole.User, SpotterAsk.TextOf(number));

    /// <summary>A whole photo of this number.</summary>
    private static PhotoToSpot Photo(long number, SpotterCare care = SpotterCare.AllPieces) =>
        new(number, new PictureToRead(new byte[] { 1 }, Strip: null), Taken, care);

    /// <summary>The request is refused for this reason, nothing was looked at, and the photo is still there.</summary>
    private async Task RequireRefusedAsync(SpotterAskFailure why, string? asker, params ChatMessage[] messages)
    {
        var refused = Assert.ThrowsAsync<SpotterAskException>(() => AskAsync(asker, streams: false, messages));

        Assert.That((refused!.Why, _spotter.Asked.Count), Is.EqualTo((why, 0)));
        await AskAsync(Asker, streams: false, Asked(17));
        Assert.That(_spotter.Asked, Is.EqualTo(new long[] { 17 }));
    }

    /// <summary>Asks the test's own spotter in a turn of this agent.</summary>
    private Task<ChatResponse> AskAsync(string? asker, bool streams, params ChatMessage[] messages) =>
        AskAsync(asker, streams, _spotter, messages);

    /// <summary>Asks this spotter in a turn of this agent, the system's words first, as the framework does.</summary>
    private async Task<ChatResponse> AskAsync(string? asker, bool streams, ISpotter spotter,
        params ChatMessage[] messages)
    {
        using var turn = TurnIdentity.Use(asker is null ? null : new TurnIdentity(asker, IsDemonstration: false));
        using var client = new SpotterProvider(spotter, _photos, Asker).Create(Model);
        ChatMessage[] sent = [new(ChatRole.System, "photo 16"), new(ChatRole.System, "No tools."), .. messages];
        return streams
            ? await client.GetStreamingResponseAsync(sent).ToChatResponseAsync()
            : await client.GetResponseAsync(sent);
    }

    /// <summary>A spotter that answers that it couldn't look.</summary>
    private sealed class Unable(Exception cause) : ISpotter
    {
        /// <inheritdoc />
        public Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken) =>
            Task.FromResult<SpotterAnswer>(
                new NotSpotted(photo.Number, photo.TakenAt, SpotterFailure.Failed, cause));
    }
}
