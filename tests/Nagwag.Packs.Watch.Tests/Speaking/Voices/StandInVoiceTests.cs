using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Pretend;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices;

/// <summary>
/// The chosen voice speaks, and its stand-in only when that one can't: once each, one at a time, within their time,
/// and never after the caller has called it off.
/// </summary>
public class StandInVoiceTests
{
    private const string Words = "a marked sentence";

    /// <summary>How long a call that should end may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>How long a call that should go on is watched, in real time.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    /// <summary>Longer than any voice may take, so only its limit can end it.</summary>
    private static readonly TimeSpan TooSlow = TimeSpan.FromMinutes(1);

    private FakeTimeProvider _clock = null!;
    private PretendVoice _azure = null!;
    private PretendVoice _piper = null!;
    private KeptLog<StandInVoice> _log = null!;

    /// <summary>A pretend voice in Azure's place and one in Piper's, on a clock the test moves.</summary>
    [SetUp]
    public void MakeTheVoices()
    {
        _clock = new FakeTimeProvider();
        _azure = new PretendVoice(_clock);
        _piper = new PretendVoice(_clock);
        _log = new KeptLog<StandInVoice>();
    }

    /// <summary>Azure refuses, so the stand-in says the same sentence, and the answer says why.</summary>
    [Test]
    public async Task WhenAzureRefuses_TheStandInSpeaks_AndTheAnswerSaysWhy()
    {
        _azure.Failure = new VoiceFailedException(VoiceFailure.Refused, statusCode: 401);

        var made = await MakeAsync();

        var asked = _piper.Asked.Select(ask => (ask.Profile.Name, ask.Words));
        Assert.Multiple(() =>
        {
            Assert.That(asked, Is.EqualTo(new[] { ("cori", Words) }));
            Assert.That(made.Sound, Is.Not.Null);
            Assert.That(made.SpokenBy?.Name, Is.EqualTo("cori"));
            Assert.That(ReasonsOf(made), Is.EqualTo(new[] { ("leah", VoiceFailure.Refused, (int?)401) }));
        });
    }

    /// <summary>With nothing wrong the chosen voice speaks, and the stand-in is never asked.</summary>
    [Test]
    public async Task TheChosenVoice_SpeaksAlone_WhenItCan()
    {
        var made = await MakeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(made.SpokenBy?.Name, Is.EqualTo("leah"));
            Assert.That(made.Failed, Is.Empty);
            Assert.That(_piper.Asked, Is.Empty);
        });
    }

    /// <summary>A sentence goes, word for word, to the voice chosen for its own language.</summary>
    [Test]
    public async Task ASentence_GoesToTheVoiceOfItsLanguage()
    {
        await StandIn().MakeAsync(Words, SpokenLanguage.Afrikaans, CancellationToken.None).WaitAsync(Patience);

        var asked = _azure.Asked.Select(ask => (ask.Profile.Name, ask.Words));
        Assert.That(asked, Is.EqualTo(new[] { ("willem", Words) }));
    }

    /// <summary>Every other way to fail hands the sentence over too, with its status when there is one.</summary>
    [TestCase(VoiceFailure.Refused, 400)]
    [TestCase(VoiceFailure.Refused, 429)]
    [TestCase(VoiceFailure.Refused, 503)]
    [TestCase(VoiceFailure.NotReached, null)]
    [TestCase(VoiceFailure.BrokenOff, null)]
    [TestCase(VoiceFailure.BadSound, null)]
    public async Task AnyFailure_HandsTheSentenceOver(VoiceFailure why, int? status)
    {
        _azure.Failure = new VoiceFailedException(why, status);

        var made = await MakeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(made.SpokenBy?.Name, Is.EqualTo("cori"));
            Assert.That(ReasonsOf(made), Is.EqualTo(new[] { ("leah", why, status) }));
        });
    }

    /// <summary>Azure has 4 seconds: at 3,999 ms it is still waited for, and at 4,000 the stand-in speaks.</summary>
    [Test]
    public async Task ASlowAzure_IsLeftAfterFourSeconds()
    {
        _azure.TakesToMake = TooSlow;

        var making = StandIn().MakeAsync(Words, SpokenLanguage.English, CancellationToken.None);
        _clock.Advance(TimeSpan.FromMilliseconds(3_999));

        // A voice left too soon would have handed the sentence over here.
        await Task.Delay(Moment);
        var isAskedTooSoon = _piper.Asked.Count > 0;
        _clock.Advance(TimeSpan.FromMilliseconds(1));
        var made = await making.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(isAskedTooSoon, Is.False, "the stand-in is asked too soon");
            Assert.That(made.SpokenBy?.Name, Is.EqualTo("cori"));
            Assert.That(ReasonsOf(made), Is.EqualTo(new[] { ("leah", VoiceFailure.TimedOut, (int?)null) }));
        });
    }

    /// <summary>A voice whose time is up is waited for until it has ended, so two are never busy at once.</summary>
    [Test]
    public async Task AVoiceStillEnding_KeepsTheStandInWaiting()
    {
        var letGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var making = StandIn(azure: EndsLate(letGo.Task))
            .MakeAsync(Words, SpokenLanguage.English, CancellationToken.None);
        _clock.Advance(TimeSpan.FromSeconds(4));

        // A voice left behind while it is still ending would have handed the sentence over here.
        await Task.Delay(Moment);
        var isAskedTooSoon = _piper.Asked.Count > 0;
        letGo.SetResult();
        var made = await making.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(isAskedTooSoon, Is.False, "the stand-in is asked while the other voice is still ending");
            Assert.That(made.SpokenBy?.Name, Is.EqualTo("cori"));
            Assert.That(ReasonsOf(made), Is.EqualTo(new[] { ("leah", VoiceFailure.TimedOut, (int?)null) }));
        });
    }

    /// <summary>When the stand-in can't speak either there is no sound, and both reasons are there in order.</summary>
    [Test]
    public async Task WhenBothFail_ThereIsNoSound_AndBothReasonsAreThere()
    {
        _azure.Failure = new VoiceFailedException(VoiceFailure.NotReached);
        _piper.TakesToMake = TooSlow;

        var making = StandIn().MakeAsync(Words, SpokenLanguage.English, CancellationToken.None);
        _clock.Advance(TimeSpan.FromMilliseconds(4_999));
        await Task.Delay(Moment);
        var isOverTooSoon = making.IsCompleted;
        _clock.Advance(TimeSpan.FromMilliseconds(1));
        var made = await making.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(isOverTooSoon, Is.False, "Piper has 5 seconds");
            Assert.That(made.Sound, Is.Null);
            Assert.That(made.SpokenBy, Is.Null);
            Assert.That(ReasonsOf(made), Is.EqualTo(new[]
            {
                ("leah", VoiceFailure.NotReached, (int?)null),
                ("cori", VoiceFailure.TimedOut, (int?)null)
            }));
        });
    }

    /// <summary>A failing voice is asked once for a sentence, and once again for the next.</summary>
    [Test]
    public async Task AFailingVoice_IsAskedOnce_AndAgainForTheNextSentence()
    {
        _azure.Failure = new VoiceFailedException(VoiceFailure.Refused, statusCode: 503);
        var voice = StandIn();

        await voice.MakeAsync(Words, SpokenLanguage.English, CancellationToken.None).WaitAsync(Patience);
        var askedForOne = _azure.Asked.Count;
        _azure.Failure = null;
        var next = await voice.MakeAsync(Words, SpokenLanguage.English, CancellationToken.None).WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(askedForOne, Is.EqualTo(1));
            Assert.That(_azure.Asked, Has.Count.EqualTo(2));
            Assert.That(next.SpokenBy?.Name, Is.EqualTo("leah"));
        });
    }

    /// <summary>A voice known to be out, as Azure is with no key, is never asked for a sound.</summary>
    [Test]
    public async Task AVoiceThatIsOut_IsNeverAsked()
    {
        _azure.Out = VoiceFailure.NoKey;

        var made = await MakeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_azure.Asked, Is.Empty);
            Assert.That(made.SpokenBy?.Name, Is.EqualTo("cori"));
            Assert.That(ReasonsOf(made), Is.EqualTo(new[] { ("leah", VoiceFailure.NoKey, (int?)null) }));
        });
    }

    /// <summary>A chosen Piper voice speaks without Azure being asked, and has nobody to stand in for it.</summary>
    [Test]
    public async Task AChosenPiperVoice_NeverAsksAzure_EvenWhenItFails()
    {
        var spoken = await MakeAsync(english: "cori");
        _piper.Failure = new VoiceFailedException(VoiceFailure.ExitFailed);
        var silent = await MakeAsync(english: "cori");

        Assert.Multiple(() =>
        {
            Assert.That(spoken.SpokenBy?.Name, Is.EqualTo("cori"));
            Assert.That(silent.Sound, Is.Null);
            Assert.That(ReasonsOf(silent), Is.EqualTo(new[] { ("cori", VoiceFailure.ExitFailed, (int?)null) }));
            Assert.That(_azure.Asked, Is.Empty);
        });
    }

    /// <summary>A sentence that sounds for 15 seconds is said, by the voice that was chosen.</summary>
    [Test]
    public async Task ASoundOfFifteenSeconds_IsNotTooLong()
    {
        _azure.SoundLasts = TimeSpan.FromSeconds(15);

        var made = await MakeAsync();

        Assert.That(made.Sound?.Duration, Is.EqualTo(TimeSpan.FromSeconds(15)));
    }

    /// <summary>
    /// A sentence that is too long isn't tried in another voice: one sample past 15 seconds, or the voice saying so.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ASentenceThatIsTooLong_IsNotHandedOver(bool isSaidByTheVoice)
    {
        // One sample is 453 ticks and a half.
        _azure.SoundLasts = TimeSpan.FromSeconds(15) + TimeSpan.FromTicks(453);
        _azure.Failure = isSaidByTheVoice ? new VoiceFailedException(VoiceFailure.TooLong) : null;

        var made = await MakeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(made.Sound, Is.Null);
            Assert.That(ReasonsOf(made), Is.EqualTo(new[] { ("leah", VoiceFailure.TooLong, (int?)null) }));
            Assert.That(_piper.Asked, Is.Empty);
        });
    }

    /// <summary>Called off while the chosen voice is busy, it ends as called off and nobody else is asked.</summary>
    [Test]
    public async Task CalledOffWhileAVoiceIsBusy_NoOtherIsAsked()
    {
        _azure.TakesToMake = TooSlow;
        using var calledOff = new CancellationTokenSource();

        var making = StandIn().MakeAsync(Words, SpokenLanguage.English, calledOff.Token);
        await calledOff.CancelAsync();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await making.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_piper.Asked, Is.Empty);
        });
    }

    /// <summary>Called off while a voice whose time was up is still ending, nobody else is asked either.</summary>
    [Test]
    public async Task CalledOffWhileAVoiceIsStillEnding_NoOtherIsAsked()
    {
        var letGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var calledOff = new CancellationTokenSource();

        var making = StandIn(azure: EndsLate(letGo.Task)).MakeAsync(Words, SpokenLanguage.English, calledOff.Token);
        _clock.Advance(TimeSpan.FromSeconds(4));
        await calledOff.CancelAsync();
        letGo.SetResult();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await making.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_piper.Asked, Is.Empty);
        });
    }

    /// <summary>A voice that fails because it was called off doesn't hand the sentence over.</summary>
    [Test]
    public async Task AVoiceThatFailsWhenCalledOff_HandsNothingOver()
    {
        using var calledOff = new CancellationTokenSource();
        var breaksOff = new MadeUpVoice(async cancellationToken =>
        {
            await BeCalledOffAsync(cancellationToken);
            throw new VoiceFailedException(VoiceFailure.BrokenOff);
        });

        var making = StandIn(azure: breaksOff).MakeAsync(Words, SpokenLanguage.English, calledOff.Token);
        await calledOff.CancelAsync();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await making.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_piper.Asked, Is.Empty);
        });
    }

    /// <summary>A sentence already called off asks nobody.</summary>
    [Test]
    public void ASentenceAlreadyCalledOff_AsksNobody()
    {
        var making = StandIn().MakeAsync(Words, SpokenLanguage.English, new CancellationToken(canceled: true));

        Assert.Multiple(() =>
        {
            Assert.That(async () => await making.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_azure.Asked, Is.Empty);
            Assert.That(_piper.Asked, Is.Empty);
        });
    }

    /// <summary>A mistake in a voice's own code comes out as it is, and isn't hidden behind the stand-in.</summary>
    [Test]
    public void AMistakeInAVoice_ComesOut()
    {
        var broken = new MadeUpVoice(_ => throw new InvalidOperationException());

        var making = StandIn(azure: broken).MakeAsync(Words, SpokenLanguage.English, CancellationToken.None);

        Assert.That(async () => await making.WaitAsync(Patience), Throws.InvalidOperationException);
    }

    /// <summary>The log says who made the sentence, how long it took, who failed and why, never the words.</summary>
    [Test]
    public async Task TheLog_KeepsWhoAndHowLong_AndNeverTheWords()
    {
        _azure.Failure = new VoiceFailedException(VoiceFailure.Refused, statusCode: 401);
        _piper.TakesToMake = TimeSpan.FromMilliseconds(1_200);

        var making = StandIn().MakeAsync(Words, SpokenLanguage.English, CancellationToken.None);
        _clock.Advance(TimeSpan.FromMilliseconds(1_200));
        await making.WaitAsync(Patience);

        // The words have 17 characters, at 80 ms each. Written out whole, so there is no room for the words in them.
        Assert.That(_log.Lines, Is.EqualTo(new[]
        {
            (LogLevel.Warning, "The voice leah made no sound: refused, and its service answered 401."),
            (LogLevel.Information, "The voice cori made 17 characters into 1360 ms of sound, in 1200 ms.")
        }));
    }

    /// <summary>A failure with no status is a warning without one.</summary>
    [Test]
    public async Task AFailureWithNoStatus_IsLoggedWithoutOne()
    {
        _azure.Out = VoiceFailure.NoKey;

        await MakeAsync();

        Assert.That(_log.Lines, Has.Some.EqualTo((LogLevel.Warning, "The voice leah made no sound: no_key.")));
    }

    /// <summary>The marked words made in English, with this voice chosen, and what came of them.</summary>
    private Task<MadeSpeech> MakeAsync(string english = "leah") =>
        StandIn(english).MakeAsync(Words, SpokenLanguage.English, CancellationToken.None).WaitAsync(Patience);

    /// <summary>What is tested, over the pretend voices, or another one in Azure's place.</summary>
    private StandInVoice StandIn(string english = "leah", IVoiceProvider? azure = null)
    {
        var providers = new Dictionary<VoiceProviderName, IVoiceProvider>
        {
            [VoiceProviderName.Azure] = azure ?? _azure,
            [VoiceProviderName.Piper] = _piper
        };
        return new StandInVoice(Choosing(english), providers, VoiceLimits.Default, _clock, _log);
    }

    /// <summary>A voice that never makes its sound, and once called off only ends when the test lets it.</summary>
    private MadeUpVoice EndsLate(Task letGo) => new(async cancellationToken =>
    {
        await BeCalledOffAsync(cancellationToken);
        await letGo;
        throw new OperationCanceledException(cancellationToken);
    });

    /// <summary>Waits until a voice is called off, and goes on without a throw.</summary>
    private async Task BeCalledOffAsync(CancellationToken cancellationToken) =>
        await Task.Delay(TooSlow, _clock, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

    /// <summary>Each voice that failed, by its short name, with why and its status.</summary>
    private static IEnumerable<(string, VoiceFailure, int?)> ReasonsOf(MadeSpeech made) =>
        made.Failed.Select(voice => (voice.Profile.Name, voice.Why, voice.StatusCode));

    /// <summary>This voice chosen for English and Willem for Afrikaans, where no test needs his stand-in.</summary>
    private static ChosenVoices Choosing(string english)
    {
        var options = new VoiceOptions
        {
            Afrikaans = "willem",
            English = english,
            Profiles = new Dictionary<string, VoiceProfileOptions>
            {
                ["willem"] = new()
                {
                    Provider = "azure",
                    Voice = "af-ZA-WillemNeural",
                    Language = "afrikaans"
                },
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

    /// <summary>A voice that does what a test says, for the ways to end that the pretend one doesn't have.</summary>
    private sealed class MadeUpVoice(Func<CancellationToken, Task<SpeechSound>> make) : IVoiceProvider
    {
        /// <inheritdoc />
        public VoiceFailure? FindWhyOut(VoiceProfile profile) => null;

        /// <inheritdoc />
        public Task<SpeechSound> MakeAsync(VoiceProfile profile, string words, CancellationToken cancellationToken) =>
            make(cancellationToken);
    }
}
