using System.Text;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Azure;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Pretend;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Azure;

/// <summary>
/// The key and the words go to Azure and nowhere else: not into the log, not into the answer and not into an error,
/// however the sentence ended. The key here is made up, and a fake stands where Azure would.
/// </summary>
public class AzureKeyTests
{
    private const string MadeUpKey = "a-made-up-key";
    private const string Words = "a marked sentence";

    /// <summary>What a service that repeats everything it was sent would say.</summary>
    private const string Repeated = $"{MadeUpKey} {Words}";

    /// <summary>How long a call that should end may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>
    /// However Azure ends a sentence, the key and the words are in what it was sent and in nothing that is left behind.
    /// </summary>
    [TestCaseSource(nameof(Endings))]
    public async Task TheKeyAndTheWords_GoToAzure_AndNowhereElse(FakeAzure azure, VoiceFailure? why)
    {
        using var voice = VoiceOver(azure);

        var left = await SayAsync(voice, "leah", CancellationToken.None);

        // A search of a sentence that ended another way would prove nothing about this one.
        var thrown = why is null ? null : typeof(VoiceFailedException);
        var failure = left.Failure as VoiceFailedException;
        Assert.Multiple(() =>
        {
            Assert.That(left.Failure?.GetType(), Is.EqualTo(thrown));
            Assert.That(failure?.Why, Is.EqualTo(why));
            Assert.That(failure?.InnerException, Is.Null, "an error underneath can carry anybody's words");
        });
        AssertOnlyAzureHasThem(azure, left);
    }

    /// <summary>Called off while Azure is busy, the sentence leaves nothing behind either.</summary>
    [Test]
    public async Task CalledOff_TheKeyAndTheWords_AreNowhereElse()
    {
        var azure = new FakeAzure { IsSilent = true };
        using var voice = VoiceOver(azure);
        using var stop = new CancellationTokenSource();

        var saying = SayAsync(voice, "leah", stop.Token);
        Assert.That(async () => await azure.Reached.WaitAsync(Patience), Throws.Nothing, "Azure was never asked");
        await stop.CancelAsync();
        var left = await saying;

        Assert.That(left.Failure, Is.InstanceOf<OperationCanceledException>());
        AssertOnlyAzureHasThem(azure, left);
    }

    /// <summary>
    /// A key with a line break in it would write a header of its own, so it never leaves, and the error that says so
    /// doesn't repeat it.
    /// </summary>
    [Test]
    public void AKeyWithALineBreak_IsNeverSent()
    {
        var azure = new FakeAzure();
        using var voice = VoiceOver(azure, $"{MadeUpKey}\r\nX-More: 1");
        var leah = Choosing("leah").Of(SpokenLanguage.English);

        var thrown = Assert.CatchAsync(() => voice.MakeAsync(leah, Words, CancellationToken.None).WaitAsync(Patience));

        // Its type and not the error itself, so a failure here doesn't print what the error says.
        Assert.Multiple(() =>
        {
            Assert.That(thrown?.GetType(), Is.EqualTo(typeof(FormatException)));
            Assert.That(Search($"{thrown}"), Is.Empty);
            Assert.That(azure.Asked, Is.Null, "Azure was asked");
        });
    }

    /// <summary>
    /// The search finds what is there: a key and the words put into an error on purpose, and a key in the voice's own
    /// name, which the log and the answer both hold.
    /// </summary>
    [Test]
    public async Task TheSearch_FindsWhatWasPutThereOnPurpose()
    {
        var leaking = new HttpRequestException(Repeated);
        var voice = new PretendVoice(new FakeTimeProvider())
        {
            Failure = new VoiceFailedException(VoiceFailure.NotReached, failure: leaking)
        };

        var left = await SayAsync(voice, name: MadeUpKey, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(Search(left.Log), Is.EqualTo(new[] { MadeUpKey }));
            Assert.That(Search(left.Answer), Is.EqualTo(new[] { MadeUpKey }));
            Assert.That(Search(left.Errors), Is.EqualTo(new[] { MadeUpKey, Words }));
        });
    }

    /// <summary>
    /// Each way Azure can end a sentence, and why there is no sound then. All but the good one repeat the key and the
    /// words, as the worst of services could.
    /// </summary>
    private static IEnumerable<TestCaseData> Endings()
    {
        var whole = SpeechSound.FromSamples(new byte[SpeechSound.BytesPerSecond]).Wav.ToArray();
        var half = whole[..(whole.Length / 2)];
        var refusal = new AnswerBody(Encoding.UTF8.GetBytes(Repeated));
        var webPage = new AnswerBody(Encoding.UTF8.GetBytes($"<!DOCTYPE html><p>{Repeated}</p>"));
        var brokenOff = new AnswerBody(half, new HttpIOException(HttpRequestError.ResponseEnded, Repeated));

        yield return Ending("a sound", new FakeAzure { Body = new AnswerBody(whole) }, why: null);
        yield return Ending("a refusal", new FakeAzure { Status = 401, Body = refusal }, VoiceFailure.Refused);
        yield return Ending("a web page", new FakeAzure { Body = webPage }, VoiceFailure.BadSound);
        yield return Ending("half a sound", new FakeAzure { Body = brokenOff }, VoiceFailure.BrokenOff);
        yield return Ending("no connection", new FakeAzure { Failure = new HttpRequestException(Repeated) },
            VoiceFailure.NotReached);
    }

    /// <summary>One ending, shown by these words, and why it gives no sound, or none when it gives one.</summary>
    private static TestCaseData Ending(string what, FakeAzure azure, VoiceFailure? why) =>
        new TestCaseData(azure, why).SetArgDisplayNames(what);

    /// <summary>The voice under test, over a fake Azure, with the made-up key or another one.</summary>
    private static AzureVoice VoiceOver(FakeAzure azure, string key = MadeUpKey)
    {
        var somewhere = new Uri("https://speech.invalid/v1");
        return new AzureVoice(azure, somewhere, key, VoiceLimits.Default);
    }

    /// <summary>Both are found in what Azure was sent, and neither in anything that was left behind.</summary>
    private static void AssertOnlyAzureHasThem(FakeAzure azure, LeftBehind left)
    {
        Assert.That(Search(TextOf(azure.Asked)), Is.EqualTo(new[] { MadeUpKey, Words }), "Azure wasn't sent both");
        Assert.Multiple(() =>
        {
            Assert.That(Search(left.Log), Is.Empty);
            Assert.That(Search(left.Answer), Is.Empty);
            Assert.That(Search(left.Errors), Is.Empty);
        });
    }

    /// <summary>Which of the two are in this text, the key first.</summary>
    private static string[] Search(string text) => [.. new[] { MadeUpKey, Words }.Where(text.Contains)];

    /// <summary>What Azure was sent, its headers and its body, as text.</summary>
    private static string TextOf(FakeAzure.AskedRequest? asked) => asked is null
        ? ""
        : $"{string.Join('\n', asked.Headers)}\n{Encoding.UTF8.GetString(asked.Body)}";

    /// <summary>
    /// Says one sentence in this voice, with a pretend stand-in, and gathers all that was left behind.
    /// </summary>
    private static async Task<LeftBehind> SayAsync(IVoiceProvider voice, string name,
        CancellationToken cancellationToken)
    {
        var clock = new FakeTimeProvider();
        var log = new KeptLog<StandInVoice>();
        var overheard = new OverheardVoice(voice);
        var providers = new Dictionary<VoiceProviderName, IVoiceProvider>
        {
            [VoiceProviderName.Azure] = overheard,
            [VoiceProviderName.Piper] = new PretendVoice(clock)
        };
        var standIn = new StandInVoice(Choosing(name), providers, VoiceLimits.Default, clock, log);

        var making = standIn.MakeAsync(Words, SpokenLanguage.English, cancellationToken);
        var (answer, thrown) = await EndOfAsync(making);

        var lines = string.Join('\n', log.Lines.Select(line => line.Text));
        return new LeftBehind(lines, answer, $"{overheard.Failure}\n{thrown}", overheard.Failure);
    }

    /// <summary>The answer as text with each voice that failed, or what was thrown instead of one.</summary>
    private static async Task<(string Answer, Exception? Thrown)> EndOfAsync(Task<MadeSpeech> making)
    {
        try
        {
            var made = await making.WaitAsync(Patience);
            return ($"{made}\n{string.Join('\n', made.Failed)}", null);
        }
        catch (OperationCanceledException calledOff)
        {
            return ("", calledOff);
        }
    }

    /// <summary>An Azure voice of this short name chosen for English, with a Piper voice as its stand-in.</summary>
    private static ChosenVoices Choosing(string name)
    {
        var options = new VoiceOptions
        {
            Afrikaans = "cori",
            English = name,
            Profiles = new Dictionary<string, VoiceProfileOptions>
            {
                [name] = new()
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

    /// <summary>
    /// All the text one sentence left behind, the log's lines, the answer and every error, and what the voice itself
    /// threw, or none.
    /// </summary>
    private sealed record LeftBehind(string Log, string Answer, string Errors, Exception? Failure);

    /// <summary>Passes everything on to a voice and remembers what it threw, which nobody else keeps whole.</summary>
    private sealed class OverheardVoice(IVoiceProvider voice) : IVoiceProvider
    {
        /// <summary>What the voice threw, or none.</summary>
        public Exception? Failure { get; private set; }

        /// <inheritdoc />
        public VoiceFailure? FindWhyOut(VoiceProfile profile) => voice.FindWhyOut(profile);

        /// <inheritdoc />
        public async Task<SpeechSound> MakeAsync(VoiceProfile profile, string words,
            CancellationToken cancellationToken)
        {
            try
            {
                return await voice.MakeAsync(profile, words, cancellationToken);
            }
            catch (Exception failure)
            {
                Failure = failure;
                throw;
            }
        }
    }
}
