using System.Text;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Sections;
using Nagwag.Bench.Cli.Starting.Sections.Lines;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections;

/// <summary>
/// The limits of having a picture read, as a person sets them: what is in its range reaches the reader, and anything
/// else is refused in one line that never repeats what was written.
/// </summary>
public sealed class PictureReadingOptionsTests
{
    private const string Away = "Mend it, or take it away, wherever you set it.";

    /// <summary>The committed file.</summary>
    private static IConfiguration Committed => new ConfigurationBuilder()
        .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
        .Build();

    /// <summary>A reader on the settings' limits stops a silent model at the time they set, and not before.</summary>
    [Test]
    public void Reader_WithItsSettings_GivesUpAfterTheirTime()
    {
        var limits = PictureReadingOptions.ReadFrom(Set(("OnePicture", "00:00:25"))).ToLimits();
        var clock = new FakeTimeProvider();
        using var model = new SilentModel();
        var picture = new PictureToRead(new byte[] { 1 }, null);
        _ = new PictureReader(model, limits, clock).ReadAsync([picture], CancellationToken.None);

        clock.Advance(TimeSpan.FromSeconds(25) - TimeSpan.FromTicks(1));
        var before = model.Stop.IsCancellationRequested;
        clock.Advance(TimeSpan.FromTicks(1));

        Assert.That((before, model.Stop.IsCancellationRequested), Is.EqualTo((false, true)));
    }

    /// <summary>The committed file says what the code would do without it.</summary>
    [Test]
    public void TheCommittedFile_IsAtTheCodesDefaults() => Assert.Multiple(() =>
    {
        Assert.That(PictureReadingOptions.ReadFrom(Committed), Is.EqualTo(new PictureReadingOptions()));
        Assert.That(PictureReadingOptions.ReadFrom(Committed).ToLimits(), Is.EqualTo(ReadingLimits.Default));
        Assert.That(EyePhotosOptions.ReadFrom(Committed).ToLimits(), Is.EqualTo(PhotoLimits.Default));
        Assert.That(EyeHealthOptions.ReadFrom(Committed).ToLimits(), Is.EqualTo(EyeHealthLimits.Default));
        Assert.That(EventPhotosOptions.ReadFrom(Committed).ToLimits(), Is.EqualTo(EventPhotoLimits.Default));
        Assert.That(ChatLinesOptions.ReadFrom(Committed).ToLimits(), Is.EqualTo(LineLimits.Default));
    });

    /// <summary>Each setting fills its own limit and no other.</summary>
    [Test]
    public void EachSetting_FillsItsOwnLimit()
    {
        var settings = Set(("OnePicture", "00:00:11"), ("SeveralPictures", "00:00:31"), ("PictureBytes", "4000000"),
            ("TogetherBytes", "8000000"), ("AnswerTokens", "1001"), ("ToldLines", "5"), ("ToldLetters", "101"),
            ("HeldLines", "19"), ("HeldLetters", "301"), ("FirstSide", "513"));

        var limits = PictureReadingOptions.ReadFrom(settings).ToLimits();

        var expected = ReadingLimits.Default with
        {
            OnePicture = TimeSpan.FromSeconds(11),
            SeveralPictures = TimeSpan.FromSeconds(31),
            PictureBytes = 4_000_000,
            TogetherBytes = 8_000_000,
            AnswerTokens = 1001,
            Told = new FormRoom(Lines: 5, Letters: 101),
            Held = new FormRoom(Lines: 19, Letters: 301),
            FirstSide = 513
        };
        Assert.That(limits, Is.EqualTo(expected));
    }

    /// <summary>Both ends of a range start the chat, and one step past either stops it, by name and range.</summary>
    [TestCase("OnePicture", "00:00:10", "00:01:30", "00:00:09", "00:01:31")]
    [TestCase("SeveralPictures", "00:00:30", "00:02:00", "00:00:29", "00:02:01")]
    [TestCase("PictureBytes", "3145728", "7340032", "3145727", "7340033")]
    [TestCase("TogetherBytes", "7340032", "20971520", "7340031", "20971521")]
    [TestCase("AnswerTokens", "1000", "8000", "999", "8001")]
    [TestCase("ToldLines", "4", "18", "3", "19")]
    [TestCase("ToldLetters", "100", "300", "99", "301")]
    [TestCase("HeldLines", "18", "36", "17", "37")]
    [TestCase("HeldLetters", "300", "600", "299", "601")]
    [TestCase("FirstSide", "512", "2576", "511", "2577")]
    public void ARange_TakesItsEnds_AndNothingPastThem(string name, string least, string most, string under,
        string over)
    {
        var refused = $"PictureReading:{name} is outside its range: it may be from {least} to {most}. {Away}";

        Assert.Multiple(() =>
        {
            Assert.That(() => PictureReadingOptions.ReadFrom(Set((name, least))), Throws.Nothing);
            Assert.That(() => PictureReadingOptions.ReadFrom(Set((name, most))), Throws.Nothing);
            Assert.That(RefusalOf(Set((name, under))), Is.EqualTo(refused));
            Assert.That(RefusalOf(Set((name, over))), Is.EqualTo(refused));
        });
    }

    /// <summary>What can't be read may be a key that was pasted there, so it is never repeated.</summary>
    [TestCase("""{ "PictureReading": { "AnswerTokens": "sk-made-up-key" } }""", TestName = "AWord")]
    [TestCase("""{ "PictureReading": { "AnswerTokens": "" } }""", TestName = "ABlank")]
    [TestCase("""{ "PictureReading": { "AnswerTokens": null } }""", TestName = "ANull")]
    [TestCase("""{ "PictureReading": { "AnswerTokens": { "Most": "sk-made-up-key" } } }""", TestName = "AGroup")]
    public void AValueThatCantBeRead_IsRefused_AndNotQuoted(string json) => Assert.That(RefusalOf(Json(json)),
        Is.EqualTo($"PictureReading:AnswerTokens can't be read. It may be from 1000 to 8000. {Away}"));

    /// <summary>A misspelt name would leave the default in force without a word.</summary>
    [Test]
    public void AnUnknownKey_IsRefused_ByItsNameAlone() => Assert.That(
        RefusalOf(Set(("OnePictures", "sk-made-up-key"))),
        Is.EqualTo("No setting takes PictureReading:OnePictures. Take it away, wherever you set it."));

    /// <summary>A null or a word where the group of settings belongs is refused too.</summary>
    [TestCase("""{ "PictureReading": null }""", TestName = "ANullInItsPlace")]
    [TestCase("""{ "PictureReading": {} }""", TestName = "AnEmptyGroup")]
    [TestCase("""{ "PictureReading": "sk-made-up-key" }""", TestName = "AWordInItsPlace")]
    public void WhatIsNoGroup_IsRefused(string json) => Assert.That(RefusalOf(Json(json)),
        Is.EqualTo("PictureReading holds no group of settings. Take it away, wherever you set it."));

    /// <summary>The words these settings are refused with.</summary>
    private static string RefusalOf(IConfiguration settings) =>
        Assert.Throws<DamagedSettingsException>(() => PictureReadingOptions.ReadFrom(settings))!.Message;

    /// <summary>These settings of the group, and no others.</summary>
    private static IConfiguration Set(params (string Name, string Value)[] settings) => new ConfigurationBuilder()
        .AddInMemoryCollection(settings.ToDictionary(set => $"PictureReading:{set.Name}", string? (set) => set.Value))
        .Build();

    /// <summary>The settings a file with this text holds.</summary>
    private static IConfiguration Json(string text) =>
        new ConfigurationBuilder().AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(text))).Build();

    /// <summary>A model that never answers, and keeps the word to stop it was handed.</summary>
    private sealed class SilentModel : IChatClient
    {
        /// <summary>What tells it to stop.</summary>
        public CancellationToken Stop { get; private set; }

        /// <inheritdoc />
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            Stop = cancellationToken;
            return new TaskCompletionSource<ChatResponse>().Task;
        }

        /// <inheritdoc />
        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("The reader never streams.");

        /// <inheritdoc />
        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        /// <summary>It holds nothing to let go.</summary>
        public void Dispose()
        {
        }
    }
}
