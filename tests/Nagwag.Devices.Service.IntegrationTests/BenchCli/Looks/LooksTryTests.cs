using LouisAgent.Core.Pricing.Rates;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Looks;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Looks;

/// <summary>
/// The run that has a model look twice at each photo of a folder, with a pretend model and a photo from the pretend
/// camera. What a real model makes of a photo is for a person to run and see.
/// </summary>
[Category("Integration")]
public sealed class LooksTryTests
{
    private const string Quick = """
        {"count":1,"who":"man","where":"left","sure":true,"boxes":[{"left":100,"top":200,"right":300,"bottom":600}]}
        """;

    private const string Full = """
        {"seen":[],"cannot_tell":[],"people":"one","writing_to_you":false,"persons":[{"word":"man","looks":
        {"clothing":"coat","colour":"black","hat":"cap","shoes":"boots","carries":"nothing"},
        "left":100,"top":200,"right":300,"bottom":600}],"marks":[]}
        """;

    /// <summary>
    /// Each photo gets a marked copy of either look, in a folder beside it, and a line that says what it took. An
    /// answer that is no reading costs that look alone.
    /// </summary>
    [Test]
    public async Task EachPhoto_IsLookedAtTwice_WithACopyOfEither()
    {
        var folder = Directory.CreateTempSubdirectory("nagwag-looks-").FullName;
        try
        {
            foreach (var name in (string[])["a.jpg", "b.jpg"])
                File.Copy(RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"),
                    Path.Combine(folder, name));
            using var model = new AnsweringModel([Quick, Full, "nothing", Full]);
            var reader = new LiveReader(model, "a pretend model", DisplayCurrency.Charged("USD"));
            using var screen = new StringWriter();

            var ended = await new LooksTry(reader, ReadingLimits.Default with { Places = new Thousandths() }, screen)
                .RunAsync(AskedPhotos.From(folder));

            Assert.That(ended, Is.EqualTo(EvalVerdict.Passed));
            Assert.That(Directory.GetFiles(Path.Combine(folder, "marked")).Select(Path.GetFileName),
                Is.EquivalentTo(new[] { "a.quick.jpg", "a.full.jpg", "b.full.jpg" }));
            Assert.That(screen.ToString(), Does.Contain("a, quick: 1 boxes").And.Contain("a, full: 1 boxes")
                .And.Contain("tokens in 7, tokens out 3").And.Contain("b, quick: not read").And.Contain("(no_form)"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Photos inside the repository are never read, since it is public.</summary>
    [Test]
    public void AFolderInTheRepository_IsRefused()
    {
        var asked = AskedPhotos.From(RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures"));

        Assert.That(asked.Files, Is.Empty);
        Assert.That(asked.WhyNone, Does.Contain("is in the repository"));
    }

    /// <summary>A model that gives these answers one after another, each for the same few tokens.</summary>
    private sealed class AnsweringModel(string[] answers) : IChatClient
    {
        private int _given;

        /// <inheritdoc />
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default) => Task.FromResult(
            new ChatResponse(new ChatMessage(ChatRole.Assistant, answers[_given++]))
            {
                FinishReason = ChatFinishReason.Stop,
                Usage = new UsageDetails { InputTokenCount = 7, OutputTokenCount = 3 }
            });

        /// <inheritdoc />
        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }
}
