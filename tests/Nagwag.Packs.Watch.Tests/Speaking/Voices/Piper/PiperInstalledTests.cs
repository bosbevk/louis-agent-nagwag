using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Piper;
using Nagwag.Packs.Watch.Speaking.Voices.Pretend;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Piper;

/// <summary>Where Piper or one of its voices isn't on this computer, its voice says so and starts nothing.</summary>
public class PiperInstalledTests
{
    private const string Model = "af_ZA-google-medium";

    /// <summary>How long a call that should end may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private static readonly VoiceProfile Piper4 =
        new("piper4", VoiceProviderName.Piper, Model, SpokenLanguage.Afrikaans, Speaker: 3, StandIn: null);

    private PiperFolder _folder = null!;

    /// <summary>A folder with the program and the Afrikaans voice in it.</summary>
    [SetUp]
    public void MakeTheFolder()
    {
        _folder = new PiperFolder();
        _folder.AddVoice(Model);
    }

    /// <summary>Takes the folder away.</summary>
    [TearDown]
    public void TakeTheFolderAway() => _folder.Dispose();

    /// <summary>With no program in the settings, or one that isn't there, Piper isn't installed.</summary>
    [TestCase(null)]
    [TestCase("no-such-program")]
    public void WithNoProgram_ItIsNotInstalled(string? program)
    {
        using var voice = VoiceOver(_folder.Options with { Program = program! }, new FakePiper([]));

        Assert.That(voice.FindWhyOut(Piper4), Is.EqualTo(VoiceFailure.NotInstalled));
    }

    /// <summary>A voice that wasn't downloaded isn't installed, and asking it for a sentence starts no Piper.</summary>
    [Test]
    public void AVoiceNotDownloaded_IsNotInstalled_AndStartsNoPiper()
    {
        var piper = FakePiper.Ended(exitCode: 0, samples: [0, 0]);
        using var voice = VoiceOver(_folder.Options, piper);
        var elsewhere = Piper4 with { Voice = "en_GB-cori-medium" };

        var failure = Assert.CatchAsync(() => voice.MakeAsync(elsewhere, "a sentence", CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(voice.FindWhyOut(Piper4), Is.Null, "the one that is there");
            Assert.That(voice.FindWhyOut(elsewhere), Is.EqualTo(VoiceFailure.NotInstalled));
            Assert.That((failure as VoiceFailedException)?.Why, Is.EqualTo(VoiceFailure.NotInstalled));
            Assert.That(piper.Arguments, Is.Null);
        });
    }

    /// <summary>
    /// A name that leads out of the voices' folder is no voice, even with both files there, and starts no Piper.
    /// </summary>
    [TestCase(@"..\x")]
    [TestCase("../x")]
    public void ANameThatLeadsElsewhere_IsNotInstalled_AndStartsNoPiper(string name)
    {
        _folder.AddVoice(name);
        var piper = FakePiper.Ended(exitCode: 0, samples: [0, 0]);
        using var voice = VoiceOver(_folder.Options, piper);
        var elsewhere = Piper4 with { Voice = name };

        var failure = Assert.CatchAsync(() => voice.MakeAsync(elsewhere, "a sentence", CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(File.Exists(_folder.PathOf($"{name}.onnx")), Is.True, "the file is really there");
            Assert.That(voice.FindWhyOut(elsewhere), Is.EqualTo(VoiceFailure.NotInstalled));
            Assert.That((failure as VoiceFailedException)?.Why, Is.EqualTo(VoiceFailure.NotInstalled));
            Assert.That(piper.Arguments, Is.Null);
        });
    }

    /// <summary>
    /// Somebody can put a voice there while we run. One that sounds at another rate than the speaker plays gives no
    /// sound we can use, so no Piper is started for it.
    /// </summary>
    [Test]
    public void AVoiceAtAnotherRate_IsABadSound_AndStartsNoPiper()
    {
        _folder.AddVoice(Model, says: """{ "audio": { "sample_rate": 16000 }, "num_speakers": 9 }""");
        var piper = FakePiper.Ended(exitCode: 0, samples: [0, 0]);
        using var voice = VoiceOver(_folder.Options, piper);

        var failure = Assert.CatchAsync(() => voice.MakeAsync(Piper4, "a sentence", CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(voice.FindWhyOut(Piper4), Is.EqualTo(VoiceFailure.BadSound));
            Assert.That((failure as VoiceFailedException)?.Why, Is.EqualTo(VoiceFailure.BadSound));
            Assert.That(piper.Arguments, Is.Null, "a Piper was started");
        });
    }

    /// <summary>
    /// A program or a folder on another computer makes no voice at all, and the error doesn't repeat the path.
    /// </summary>
    [Test]
    public void APathToAnotherComputer_MakesNoVoice([Values] bool isTheProgram)
    {
        const string elsewhere = "//another-pc/voices";
        var options = isTheProgram
            ? _folder.Options with { Program = elsewhere }
            : _folder.Options with { VoicesFolder = elsewhere };

        var refusal = Assert.Throws<ArgumentException>(() => MakeAProgramsVoice(options).Dispose());

        Assert.Multiple(() =>
        {
            Assert.That(refusal?.ParamName, Is.EqualTo("options"));
            Assert.That(refusal?.ToString(), Does.Not.Contain("another-pc"));
        });
    }

    /// <summary>Where Piper isn't used both paths are blank, and that makes a voice that isn't installed.</summary>
    [Test]
    public void WithBlankPaths_ThereIsAVoice_ThatIsNotInstalled()
    {
        using var voice = MakeAProgramsVoice(new PiperVoiceOptions());

        Assert.That(voice.FindWhyOut(Piper4), Is.EqualTo(VoiceFailure.NotInstalled));
    }

    /// <summary>
    /// With only the stand-in's files missing, the chosen voice speaks and nothing is said to have failed.
    /// </summary>
    [Test]
    public async Task WithOnlyTheStandInMissing_TheChosenVoiceSpeaks()
    {
        var piper = FakePiper.Ended(exitCode: 0, samples: [0, 0]);
        using var voice = VoiceOver(_folder.Options, piper);
        var clock = new FakeTimeProvider();
        var providers = new Dictionary<VoiceProviderName, IVoiceProvider>
        {
            [VoiceProviderName.Azure] = new PretendVoice(clock),
            [VoiceProviderName.Piper] = voice
        };
        var voices = LeahWithCoriBehindHer();
        var standIn = new StandInVoice(voices, providers, VoiceLimits.Default, clock, new KeptLog<StandInVoice>());

        var made = await standIn.MakeAsync("a sentence", SpokenLanguage.English, CancellationToken.None)
            .WaitAsync(Patience);

        var cori = voices.Of(SpokenLanguage.English).StandIn!;
        Assert.Multiple(() =>
        {
            Assert.That(voice.FindWhyOut(cori), Is.EqualTo(VoiceFailure.NotInstalled), "the stand-in is missing");
            Assert.That(made.SpokenBy?.Name, Is.EqualTo("leah"));
            Assert.That(made.Failed, Is.Empty);
            Assert.That(piper.Arguments, Is.Null, "a Piper was started");
        });
    }

    /// <summary>Leah chosen, with a Piper voice behind her that wasn't downloaded.</summary>
    private static ChosenVoices LeahWithCoriBehindHer()
    {
        var options = new VoiceOptions
        {
            Afrikaans = "leah",
            English = "leah",
            Profiles = new Dictionary<string, VoiceProfileOptions>
            {
                ["leah"] = new()
                {
                    Provider = "azure",
                    Voice = "en-ZA-LeahNeural",
                    Language = "english",
                    StandIn = "cori"
                },
                ["cori"] = new()
                {
                    Provider = "piper",
                    Voice = "en_GB-cori-medium",
                    Language = "english"
                }
            }
        };
        return ChosenVoices.From(options);
    }

    /// <summary>The voice our own programs make with these settings. It starts nothing until it has to speak.</summary>
    private static PiperVoice MakeAProgramsVoice(PiperVoiceOptions options) =>
        new(options, VoiceLimits.Default, new FakeTimeProvider(), new KeptLog<PiperVoice>());

    /// <summary>The voice under test with these settings, which would start this Piper.</summary>
    private static PiperVoice VoiceOver(PiperVoiceOptions options, FakePiper piper) =>
        new(options, VoiceLimits.Default, new FakeTimeProvider(), new KeptLog<PiperVoice>(), piper.StartedWith);
}
