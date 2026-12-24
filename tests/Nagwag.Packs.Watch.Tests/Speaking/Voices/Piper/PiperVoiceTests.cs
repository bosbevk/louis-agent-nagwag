using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Piper;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Piper;

/// <summary>
/// Piper's voice gives a whole sound or says why there is none, one sentence at a time, and leaves no Piper running
/// behind it. Piper itself is never started here: a fake stands in its place.
/// </summary>
public class PiperVoiceTests
{
    private const string Words = "a marked sentence";
    private const string Model = "af_ZA-google-medium";

    /// <summary>How many bytes of samples make one second.</summary>
    private const int OneSecond = 44_100;

    /// <summary>How many bytes of samples make 15 seconds, the longest a sentence may last.</summary>
    private const int FifteenSeconds = 661_500;

    /// <summary>How long a call that should end may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>How long a call that should go on is watched, in real time.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    /// <summary>The one line this voice may log.</summary>
    private static readonly (LogLevel, string) StillRuns =
        (LogLevel.Warning, "Piper was told to end and hasn't gone. No other is started until it has.");

    /// <summary>Two full paths with nothing there, since only the fake is ever started.</summary>
    private static readonly PiperVoiceOptions Settings = new()
    {
        Program = Path.Combine(Path.GetTempPath(), "nagwag-piper", "python.exe"),
        VoicesFolder = Path.Combine(Path.GetTempPath(), "nagwag-piper-voices")
    };

    private static readonly VoiceProfile Piper4 =
        new("piper4", VoiceProviderName.Piper, Model, SpokenLanguage.Afrikaans, Speaker: 3, StandIn: null);

    private FakeTimeProvider _clock = null!;
    private KeptLog<PiperVoice> _log = null!;

    /// <summary>A clock the test moves, and an empty log.</summary>
    [SetUp]
    public void StartAfresh()
    {
        _clock = new FakeTimeProvider();
        _log = new KeptLog<PiperVoice>();
    }

    /// <summary>Whatever happened, the log holds nothing of the words or of what Piper said.</summary>
    [TearDown]
    public void NothingElseIsLogged() =>
        Assert.That(_log.Lines, Is.All.EqualTo(StillRuns), "the log holds another line");

    /// <summary>A Piper that hangs has its 5 seconds, and is then ended and gone before anybody hears of it.</summary>
    [Test]
    public async Task APiperThatHangs_IsEndedAfterFiveSeconds_AndGone()
    {
        var piper = new FakePiper([]);
        using var voice = VoiceOver(piper);

        var making = StandInOver(voice).MakeAsync(Words, SpokenLanguage.Afrikaans, CancellationToken.None);
        _clock.Advance(TimeSpan.FromMilliseconds(4_999));
        await Task.Delay(Moment);
        var isEndedTooSoon = piper.HasExited;
        _clock.Advance(TimeSpan.FromMilliseconds(1));
        var made = await making.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(isEndedTooSoon, Is.False, "Piper has 5 seconds");
            Assert.That(made.Sound, Is.Null);
            Assert.That(made.Failed.Select(failed => failed.Why), Is.EqualTo(new[] { VoiceFailure.TimedOut }));
            Assert.That(piper.HasExited, Is.True, "Piper still runs");
            Assert.That(piper.IsLetGo, Is.True);
        });
    }

    /// <summary>
    /// A Piper that won't go gets 2 seconds and is then kept, and the log says so once. The sentence that was waiting
    /// is refused, and once that Piper has gone the voice speaks again.
    /// </summary>
    [Test]
    public async Task APiperThatWontGo_IsKept_AndNoOtherIsStarted()
    {
        var stuck = new FakePiper([]) { ShrugsOffKill = true };
        var next = FakePiper.Ended(exitCode: 0, Samples(OneSecond));
        using var voice = VoiceOver(stuck, next);
        using var stop = new CancellationTokenSource();

        var making = MakeAsync(voice, cancellationToken: stop.Token);
        var waiting = MakeAsync(voice);
        await stop.CancelAsync();
        Assert.That(async () => await stuck.Killed.WaitAsync(Patience), Throws.Nothing, "Piper was never ended");
        _clock.Advance(TimeSpan.FromMilliseconds(1_999));
        await Task.Delay(Moment);
        var isGivenUpTooSoon = making.IsCompleted;
        _clock.Advance(TimeSpan.FromMilliseconds(1));
        var failure = await FailureOfAsync(making);
        var refusal = await FailureOfAsync(waiting);
        var whyOut = voice.FindWhyOut(Piper4);
        var isStartedBesideIt = next.Arguments is not null;
        stuck.End(exitCode: 0);

        Assert.Multiple(() =>
        {
            Assert.That(isGivenUpTooSoon, Is.False, "it has 2 seconds to go");
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.StillRunning));
            Assert.That(refusal?.Why, Is.EqualTo(VoiceFailure.StillRunning), "the sentence that waited");
            Assert.That(whyOut, Is.EqualTo(VoiceFailure.StillRunning));
            Assert.That(isStartedBesideIt, Is.False, "a second Piper was started beside it");
            Assert.That(voice.FindWhyOut(Piper4), Is.Null);
            Assert.That(async () => await MakeAsync(voice), Throws.Nothing);
            Assert.That(_log.Lines, Is.EqualTo(new[] { StillRuns }));
        });
    }

    /// <summary>
    /// Called off, it ends as called off, with Piper gone: halfway, and when all the sound is out but Piper itself
    /// still runs.
    /// </summary>
    [Test]
    public async Task CalledOff_PiperIsGoneFirst([Values] bool isSoundOut)
    {
        var piper = new FakePiper(Samples(OneSecond));
        if (isSoundOut) piper.EndSound();
        using var voice = VoiceOver(piper);
        using var stop = new CancellationTokenSource();

        var making = MakeAsync(voice, cancellationToken: stop.Token);
        await Task.Delay(Moment);
        var isOverTooSoon = making.IsCompleted;
        await stop.CancelAsync();

        Assert.Multiple(() =>
        {
            Assert.That(isOverTooSoon, Is.False, "Piper still runs");
            Assert.That(async () => await making, Throws.InstanceOf<OperationCanceledException>());
            Assert.That(piper.HasExited, Is.True);
            Assert.That(piper.IsLetGo, Is.True);
        });
    }

    /// <summary>A sentence already called off starts no Piper.</summary>
    [Test]
    public void ASentenceAlreadyCalledOff_StartsNoPiper()
    {
        var piper = FakePiper.Ended(exitCode: 0, Samples(OneSecond));
        using var voice = VoiceOver(piper);

        var making = MakeAsync(voice, cancellationToken: new CancellationToken(canceled: true));

        Assert.Multiple(() =>
        {
            Assert.That(async () => await making, Throws.InstanceOf<OperationCanceledException>());
            Assert.That(piper.Arguments, Is.Null);
        });
    }

    /// <summary>Of two sentences at once, the second starts its Piper only when the first one's has gone.</summary>
    [Test]
    public async Task TwoSentencesAtOnce_AreMadeOneAfterTheOther()
    {
        var first = new FakePiper(Samples(OneSecond));
        var second = FakePiper.Ended(exitCode: 0, Samples(OneSecond));
        using var voice = VoiceOver(first, second);

        var making = MakeAsync(voice);
        var waiting = MakeAsync(voice);
        await Task.Delay(Moment);
        var isStartedBesideIt = second.Arguments is not null;
        first.End(exitCode: 0);

        Assert.Multiple(() =>
        {
            Assert.That(isStartedBesideIt, Is.False, "a second Piper was started beside the first");
            Assert.That(async () => await making, Throws.Nothing);
            Assert.That(async () => await waiting, Throws.Nothing);
            Assert.That(second.Arguments, Is.Not.Null, "the second was never made");
        });
    }

    /// <summary>
    /// A sentence called off while it waits starts nothing and disturbs nobody: the one being made is finished, and
    /// only then does the next one start.
    /// </summary>
    [Test]
    public async Task CalledOffWhileItWaits_ItStartsNothing_AndTheRestGoOn()
    {
        var first = new FakePiper(Samples(OneSecond));
        var second = FakePiper.Ended(exitCode: 0, Samples(OneSecond));
        using var voice = VoiceOver(first, second);
        using var stop = new CancellationTokenSource();

        var making = MakeAsync(voice);
        var waiting = MakeAsync(voice, cancellationToken: stop.Token);
        await stop.CancelAsync();
        Assert.That(async () => await waiting, Throws.InstanceOf<OperationCanceledException>());
        var next = MakeAsync(voice);
        await Task.Delay(Moment);
        var isStartedBesideIt = second.Arguments is not null;
        first.End(exitCode: 0);

        Assert.Multiple(() =>
        {
            Assert.That(isStartedBesideIt, Is.False, "a second Piper was started beside the first");
            Assert.That(async () => await making, Throws.Nothing);
            Assert.That(async () => await next, Throws.Nothing);
            Assert.That(second.Arguments, Is.Not.Null, "the next one was never made");
        });
    }

    /// <summary>
    /// The words arrive as UTF-8 with a new line behind them, and Piper is told that was all. Words that look like one
    /// of its options are only words, and none of them is in what it was started with, where Piper would speak them.
    /// </summary>
    [Test]
    public async Task TheWords_ArriveAsUtf8_AndNowhereElse()
    {
        var piper = FakePiper.Ended(exitCode: 0, Samples(OneSecond));
        using var voice = VoiceOver(piper);

        await MakeAsync(voice, "-s Môre, reën, Jan & Piet, 083 555 0142");

        Assert.Multiple(() =>
        {
            Assert.That(piper.Heard, Is.EqualTo(new byte[]
            {
                0x2D, 0x73, 0x20, // "-s "
                0x4D, 0xC3, 0xB4, 0x72, 0x65, 0x2C, // Môre,
                0x20, 0x72, 0x65, 0xC3, 0xAB, 0x6E, 0x2C, // " reën,"
                0x20, 0x4A, 0x61, 0x6E, 0x20, 0x26, 0x20, 0x50, 0x69, 0x65, 0x74, 0x2C, // " Jan & Piet,"
                0x20, 0x30, 0x38, 0x33, 0x20, 0x35, 0x35, 0x35, 0x20, 0x30, 0x31, 0x34, 0x32, // " 083 555 0142"
                0x0A
            }));
            Assert.That(piper.IsToldAll, Is.True, "Piper still waits for more words");
            Assert.That(piper.Arguments, Is.EqualTo(ArgumentsEndingIn("-s", "3")));
        });
    }

    /// <summary>
    /// Piper is told which voice, to give bare samples, and which speaker when there is one: each a part of its own.
    /// </summary>
    [TestCase(3, new[] { "-s", "3" })]
    [TestCase(null, new string[0])]
    public async Task PiperIsStarted_WithTheVoiceAndItsSpeaker(int? speaker, string[] last)
    {
        var piper = FakePiper.Ended(exitCode: 0, Samples(OneSecond));
        using var voice = VoiceOver(piper);

        await MakeAsync(voice, profile: Piper4 with { Speaker = speaker });

        Assert.That(piper.Arguments, Is.EqualTo(ArgumentsEndingIn(last)));
    }

    /// <summary>What Piper made is the sound, sample for sample, also at the longest a sentence may last.</summary>
    [Test]
    public async Task FifteenSecondsFromPiper_AreTheSound()
    {
        var piper = FakePiper.Ended(exitCode: 0, Samples(FifteenSeconds));
        using var voice = VoiceOver(piper);

        var sound = await voice.MakeAsync(Piper4, Words, CancellationToken.None).WaitAsync(Patience);

        // Compared whole and not byte by byte, which takes long for 15 seconds of sound.
        var expected = SpeechSound.FromSamples(Samples(FifteenSeconds));
        Assert.Multiple(() =>
        {
            Assert.That(sound.Wav.Span.SequenceEqual(expected.Wav.Span), Is.True);
            Assert.That(piper.IsLetGo, Is.True);
        });
    }

    /// <summary>
    /// A Piper that ends well with no sound, or with half a sample, made a bad sound. One that says it failed did, even
    /// when a good sound came first.
    /// </summary>
    [TestCase(0, 0, VoiceFailure.BadSound)]
    [TestCase(0, 3, VoiceFailure.BadSound)]
    [TestCase(1, OneSecond, VoiceFailure.ExitFailed)]
    public async Task ABadEnding_SaysWhy(int exitCode, int sampleBytes, VoiceFailure why)
    {
        var piper = FakePiper.Ended(exitCode, Samples(sampleBytes));
        using var voice = VoiceOver(piper);

        var failure = await FailureOfAsync(MakeAsync(voice));

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(why));
            Assert.That(piper.IsLetGo, Is.True);
        });
    }

    /// <summary>
    /// A Piper that failed before it heard the words has failed, whatever writing to it or closing its input then said.
    /// </summary>
    [Test]
    public void APiperThatNoLongerListens_IsJudgedByHowItEnded()
    {
        var piper = FakePiper.Ended(exitCode: 1, []);
        piper.StopListening();
        using var voice = VoiceOver(piper);

        var making = MakeAsync(voice);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await making, Throws.InstanceOf<VoiceFailedException>()
                .With.Property(nameof(VoiceFailedException.Why)).EqualTo(VoiceFailure.ExitFailed));
            Assert.That(piper.IsLetGo, Is.True);
        });
    }

    /// <summary>When Piper can't be started, that is what it says, and never what the system said of it.</summary>
    [Test]
    public async Task APiperThatCantStart_IsNotStarted()
    {
        using var voice = new PiperVoice(Settings, VoiceLimits.Default, _clock, _log,
            _ => throw new InvalidOperationException(Words));

        var failure = await FailureOfAsync(MakeAsync(voice));

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.NotStarted));
            Assert.That(failure?.InnerException, Is.Null);
        });
    }

    /// <summary>When reading its sound fails, by any error, it is broken off and the busy Piper is ended.</summary>
    [Test]
    public async Task ASoundThatCantBeRead_IsBrokenOff_AndPiperIsGone()
    {
        var piper = new FakePiper([]);
        piper.BreakSound(new NotSupportedException(Words));
        using var voice = VoiceOver(piper);

        var failure = await FailureOfAsync(MakeAsync(voice));

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.BrokenOff));
            Assert.That(failure?.InnerException, Is.Null);
            Assert.That(piper.HasExited, Is.True);
            Assert.That(piper.IsLetGo, Is.True);
        });
    }

    /// <summary>
    /// One byte past the longest sound it stops reading and ends Piper. This one never ends by itself, so a voice
    /// that wanted the rest would never answer.
    /// </summary>
    [Test]
    public async Task ASoundTooLong_IsLeftThere_AndPiperIsGone()
    {
        var piper = new FakePiper(Samples(FifteenSeconds + 1));
        using var voice = VoiceOver(piper);

        var failure = await FailureOfAsync(MakeAsync(voice));

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.TooLong));
            Assert.That(piper.HasExited, Is.True);
            Assert.That(piper.IsLetGo, Is.True);
        });
    }

    /// <summary>
    /// When the sound is too long and Piper won't go either, the reason is that it still runs, since that also keeps
    /// the next sentence from being made.
    /// </summary>
    [Test]
    public async Task ASoundTooLong_FromAPiperThatWontGo_IsStillRunning()
    {
        var stuck = new FakePiper(Samples(FifteenSeconds + 1)) { ShrugsOffKill = true };
        using var voice = VoiceOver(stuck);

        var making = MakeAsync(voice);
        Assert.That(async () => await stuck.Killed.WaitAsync(Patience), Throws.Nothing, "Piper was never ended");
        _clock.Advance(VoiceLimits.Default.ReapBound);
        var failure = await FailureOfAsync(making);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.StillRunning));
            Assert.That(voice.FindWhyOut(Piper4), Is.EqualTo(VoiceFailure.StillRunning), "the next sentence");
        });
    }

    /// <summary>When the voice is let go, so is the Piper it kept, and a sentence after that starts no other.</summary>
    [Test]
    public async Task LettingTheVoiceGo_LetsGoOfThePiperItKept_AndStartsNoOther()
    {
        var stuck = new FakePiper([]) { ShrugsOffKill = true };
        var next = FakePiper.Ended(exitCode: 0, Samples(OneSecond));
        using var voice = VoiceOver(stuck, next);
        using var stop = new CancellationTokenSource();

        var making = MakeAsync(voice, cancellationToken: stop.Token);
        await stop.CancelAsync();
        Assert.That(async () => await stuck.Killed.WaitAsync(Patience), Throws.Nothing, "Piper was never ended");
        _clock.Advance(VoiceLimits.Default.ReapBound);
        await FailureOfAsync(making);
        var isLetGoTooSoon = stuck.IsLetGo;
        voice.Dispose();
        var late = MakeAsync(voice);

        Assert.Multiple(() =>
        {
            Assert.That(isLetGoTooSoon, Is.False);
            Assert.That(stuck.IsLetGo, Is.True, "the Piper it kept");
            Assert.That(async () => await late, Throws.InstanceOf<ObjectDisposedException>(), "a sentence after it");
            Assert.That(next.Arguments, Is.Null, "a Piper nobody would end was started");
        });
    }

    /// <summary>
    /// When the voice is let go while a sentence waits its turn, that one is refused and starts nothing. The one being
    /// made is still finished.
    /// </summary>
    [Test]
    public void LettingTheVoiceGo_RefusesTheSentenceThatWaits()
    {
        var first = new FakePiper(Samples(OneSecond));
        var second = FakePiper.Ended(exitCode: 0, Samples(OneSecond));
        using var voice = VoiceOver(first, second);

        var making = MakeAsync(voice);
        var waiting = MakeAsync(voice);
        voice.Dispose();
        first.End(exitCode: 0);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await making, Throws.Nothing, "the one being made");
            Assert.That(async () => await waiting, Throws.InstanceOf<ObjectDisposedException>(), "the one that waited");
            Assert.That(second.Arguments, Is.Null, "a Piper nobody would end was started");
        });
    }

    /// <summary>All that Piper is started with, up to its last parts.</summary>
    private static string[] ArgumentsEndingIn(params string[] last) =>
        ["-m", "piper_tts", "-m", Path.Combine(Settings.VoicesFolder, $"{Model}.onnx"), "--output-raw", .. last];

    /// <summary>The voice under test, which starts these one after the other. A start too many fails.</summary>
    private PiperVoice VoiceOver(params FakePiper[] pipers)
    {
        var waiting = new Queue<FakePiper>(pipers);
        return new PiperVoice(Settings, VoiceLimits.Default, _clock, _log,
            arguments => waiting.Dequeue().StartedWith(arguments));
    }

    /// <summary>Who speaks when, with this voice alone, which is where the 5 seconds are kept.</summary>
    private StandInVoice StandInOver(PiperVoice voice)
    {
        var options = new VoiceOptions
        {
            Afrikaans = "piper4",
            English = "piper4",
            Profiles = new Dictionary<string, VoiceProfileOptions>
            {
                ["piper4"] = new() { Provider = "piper", Voice = Model, Language = "afrikaans" }
            }
        };
        var providers = new Dictionary<VoiceProviderName, IVoiceProvider> { [VoiceProviderName.Piper] = voice };
        return new StandInVoice(ChosenVoices.From(options), providers, VoiceLimits.Default, _clock,
            new KeptLog<StandInVoice>());
    }

    /// <summary>A sentence made in this voice, given up on when it takes too long.</summary>
    private static Task MakeAsync(PiperVoice voice, string words = Words, VoiceProfile? profile = null,
        CancellationToken cancellationToken = default) =>
        voice.MakeAsync(profile ?? Piper4, words, cancellationToken).WaitAsync(Patience, CancellationToken.None);

    /// <summary>Why this sentence made no sound, or none when it did.</summary>
    private static async Task<VoiceFailedException?> FailureOfAsync(Task making)
    {
        try
        {
            await making;
            return null;
        }
        catch (VoiceFailedException failure)
        {
            return failure;
        }
    }

    /// <summary>This many bytes of samples, each unlike the one beside it, so a byte lost or moved shows.</summary>
    private static byte[] Samples(int bytes) => [.. Enumerable.Range(0, bytes).Select(at => (byte)(at % 251))];
}
