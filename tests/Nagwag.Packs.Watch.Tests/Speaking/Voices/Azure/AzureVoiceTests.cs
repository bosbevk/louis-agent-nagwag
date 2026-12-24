using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Azure;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Azure;

/// <summary>
/// Azure's voice gives a whole sound or says why there is none, and asks for exactly what it was given. Azure itself
/// is never asked here: a fake answers, and the key is made up.
/// </summary>
public class AzureVoiceTests
{
    private const string MadeUpKey = "a-made-up-key";
    private const string Words = "a marked sentence";

    /// <summary>How many bytes of samples make one second.</summary>
    private const int OneSecond = 44_100;

    /// <summary>How many bytes of samples make 15 seconds, the longest a sentence may last.</summary>
    private const int FifteenSeconds = 661_500;

    /// <summary>How long the header in front of the samples is.</summary>
    private const int HeaderBytes = 44;

    /// <summary>Where a sound's header says how many samples there are in a second.</summary>
    private const int RateAt = 24;

    /// <summary>How long a call that should end may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private static readonly Uri Somewhere = new("https://speech.invalid/v1");

    private static readonly VoiceProfile Willem =
        new("willem", VoiceProviderName.Azure, "af-ZA-WillemNeural", SpokenLanguage.Afrikaans, null, null);

    /// <summary>
    /// A sound that stops coming halfway is broken off, never "not reached", whichever way .NET says so.
    /// </summary>
    [TestCaseSource(nameof(HalfAnswers))]
    public async Task HalfAnAnswer_IsBrokenOff(AnswerBody body)
    {
        var failure = await FailureOfAsync(new FakeAzure { Body = body });

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.BrokenOff));
            Assert.That(failure?.StatusCode, Is.Null);
        });
    }

    /// <summary>Any status but 200 is a refusal with that status, and what came with it isn't read.</summary>
    [TestCase(206)]
    [TestCase(307)]
    [TestCase(400)]
    [TestCase(401)]
    [TestCase(429)]
    [TestCase(503)]
    public async Task ARefusal_KeepsItsStatus_AndIsNotRead(int status)
    {
        var azure = new FakeAzure { Status = status, Body = new AnswerBody(Wav(OneSecond)) };

        var failure = await FailureOfAsync(azure);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.Refused));
            Assert.That(failure?.StatusCode, Is.EqualTo(status));
            Assert.That(azure.Body.WasRead, Is.False);
            Assert.That(azure.Body.IsClosed, Is.True);
        });
    }

    /// <summary>With no connection there is no answer at all, and that is what it says.</summary>
    [Test]
    public async Task WithNoConnection_ItIsNotReached()
    {
        var failure = await FailureOfAsync(new FakeAzure { Failure = new HttpRequestException() });

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.NotReached));
            Assert.That(failure?.StatusCode, Is.Null);
        });
    }

    /// <summary>
    /// Azure is asked for the one kind of sound the speaker plays, with the key, in the words as they were written.
    /// </summary>
    [Test]
    public async Task TheRequest_IsExactlyWhatAzureWants()
    {
        const string markup = """<speak version="1.0" xmlns="http://www.w3.org/2001/10/synthesis" xml:lang="af-ZA"><voice name="af-ZA-WillemNeural">Môre, Jan &amp; Piet</voice></speak>""";
        var azure = new FakeAzure { Body = new AnswerBody(Wav(OneSecond)) };
        using var voice = VoiceOver(azure);

        await voice.MakeAsync(Willem, "Môre, Jan & Piet", CancellationToken.None).WaitAsync(Patience);

        var asked = azure.Asked;
        Assert.That(asked, Is.Not.Null, "Azure was never asked");
        Assert.Multiple(() =>
        {
            Assert.That(asked?.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(asked?.Address, Is.EqualTo(Somewhere));
            Assert.That(asked?.ContentType, Is.EqualTo("application/ssml+xml; charset=utf-8"));
            Assert.That(asked?.Headers, Is.EquivalentTo(new Dictionary<string, string>
            {
                ["Ocp-Apim-Subscription-Key"] = MadeUpKey,
                ["X-Microsoft-OutputFormat"] = "riff-22050hz-16bit-mono-pcm",
                ["User-Agent"] = "Nagwag"
            }));
            Assert.That(asked?.Body, Is.EqualTo(Encoding.UTF8.GetBytes(markup)));
        });
    }

    /// <summary>A whole answer is the sound, byte for byte, up to the longest a sentence may last.</summary>
    [TestCase(OneSecond)]
    [TestCase(FifteenSeconds)]
    public async Task AWholeAnswer_IsTheSound(int sampleBytes)
    {
        var sent = Wav(sampleBytes);
        using var voice = VoiceOver(new FakeAzure { Body = new AnswerBody(sent) });

        var sound = await voice.MakeAsync(Willem, Words, CancellationToken.None).WaitAsync(Patience);

        // Compared whole and not byte by byte, which takes long for 15 seconds of sound.
        Assert.That(sound.Wav.Span.SequenceEqual(sent), Is.True);
    }

    /// <summary>
    /// One byte past the longest sound it stops reading: Azure goes on sending here, so a voice that wanted the rest
    /// would never answer.
    /// </summary>
    [Test]
    public async Task ASoundTooLong_IsLeftThere()
    {
        var body = new AnswerBody(Wav(FifteenSeconds + 2)) { StaysOpen = true };

        var failure = await FailureOfAsync(new FakeAzure { Body = body });

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.TooLong));
            Assert.That(body.IsClosed, Is.True);
        });
    }

    /// <summary>
    /// An answer that is no sound the speaker can play is a bad sound, also when it is longer than any sound may be.
    /// </summary>
    [TestCaseSource(nameof(NoSounds))]
    public async Task AWholeAnswerThatIsNoSound_IsABadSound(byte[] sent)
    {
        var failure = await FailureOfAsync(new FakeAzure { Body = new AnswerBody(sent) });

        Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.BadSound));
    }

    /// <summary>Called off before Azure answers, it ends as called off and never as a failure of Azure's.</summary>
    [Test]
    public async Task CalledOff_BeforeTheAnswer_ItEnds()
    {
        var azure = new FakeAzure { IsSilent = true };
        using var voice = VoiceOver(azure);
        using var stop = new CancellationTokenSource();

        var making = voice.MakeAsync(Willem, Words, stop.Token);
        Assert.That(async () => await azure.Reached.WaitAsync(Patience), Throws.Nothing, "Azure was never asked");
        await stop.CancelAsync();

        Assert.That(async () => await making.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>Called off with half the sound in, it ends too, and lets go of the rest.</summary>
    [Test]
    public async Task CalledOff_HalfwayTheAnswer_ItLetsGo()
    {
        var body = new AnswerBody(Half(Wav(OneSecond))) { StaysOpen = true };
        using var voice = VoiceOver(new FakeAzure { Body = body });
        using var stop = new CancellationTokenSource();

        var making = voice.MakeAsync(Willem, Words, stop.Token);
        Assert.That(async () => await body.Drained.WaitAsync(Patience), Throws.Nothing, "nothing was read");
        await stop.CancelAsync();

        Assert.That(async () => await making.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(body.IsClosed, Is.True);
    }

    /// <summary>With no key it says so without asking anybody, and with one it has nothing to say.</summary>
    [TestCase("", VoiceFailure.NoKey)]
    [TestCase("  ", VoiceFailure.NoKey)]
    [TestCase(MadeUpKey, null)]
    public void WithNoKey_ItSaysSoBeforeTrying(string key, VoiceFailure? why)
    {
        var options = new AzureVoiceOptions { SpeechKey = key };
        using var voice = new AzureVoice(options, VoiceLimits.Default);

        Assert.That(voice.FindWhyOut(Willem), Is.EqualTo(why));
    }

    /// <summary>With no key nothing is sent, also when nobody asked first whether it can speak.</summary>
    [TestCase("")]
    [TestCase("  ")]
    public async Task WithNoKey_NothingIsSent(string key)
    {
        // A good sound waits there, so a voice that did ask would come back with it.
        var azure = new FakeAzure { Body = new AnswerBody(Wav(OneSecond)) };

        var failure = await FailureOfAsync(azure, key);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.NoKey));
            Assert.That(azure.Asked, Is.Null, "Azure was asked");
        });
    }

    /// <summary>
    /// Words with a character that no markup can hold are never sent. That is a mistake of whoever asked, so it comes
    /// out as one and not as a failure of the voice, and it doesn't repeat the words.
    /// </summary>
    [TestCaseSource(nameof(WordsNoMarkupHolds))]
    public void WordsNoMarkupCanHold_AreNeverSent(string words)
    {
        var azure = new FakeAzure { Body = new AnswerBody(Wav(OneSecond)) };
        using var voice = VoiceOver(azure);

        var thrown = Assert.CatchAsync(() =>
            voice.MakeAsync(Willem, words, CancellationToken.None).WaitAsync(Patience));

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.InstanceOf<ArgumentException>());
            Assert.That($"{thrown}", Does.Not.Contain("marked"));
            Assert.That(azure.Asked, Is.Null, "Azure was asked");
        });
    }

    /// <summary>The region from the settings is the only part of Azure's address that changes.</summary>
    [TestCase("southafricanorth", "https://southafricanorth.tts.speech.microsoft.com/cognitiveservices/v1")]
    [TestCase("WestEurope", "https://westeurope.tts.speech.microsoft.com/cognitiveservices/v1")]
    public void TheRegion_IsPartOfTheAddress(string region, string address)
    {
        var options = new AzureVoiceOptions { Region = region, SpeechKey = MadeUpKey };
        using var voice = new AzureVoice(options, VoiceLimits.Default);

        Assert.That(voice.Endpoint.AbsoluteUri, Is.EqualTo(address));
    }

    /// <summary>
    /// Settings that skipped their check make no voice, since the key could go to another host or bring a line of its
    /// own into the request. What they held isn't repeated.
    /// </summary>
    [TestCase("evil.example/", MadeUpKey)]
    [TestCase("a.b", MadeUpKey)]
    [TestCase("southafricanorth", "a-made-up-kéy")]
    [TestCase("southafricanorth", "a-made-up\nkey")]
    public void SettingsThatSkippedTheirCheck_MakeNoVoice(string region, string key)
    {
        var options = new AzureVoiceOptions { Region = region, SpeechKey = key };

        var refusal = Assert.Throws<ArgumentException>(() =>
        {
            using var voice = new AzureVoice(options, VoiceLimits.Default);
        });

        Assert.Multiple(() =>
        {
            Assert.That(refusal?.ParamName, Is.EqualTo("options"));
            Assert.That(refusal?.Message, Does.Not.Contain(region).And.Not.Contain(key));
            Assert.That(refusal?.InnerException, Is.Null);
        });
    }

    /// <summary>
    /// The connection a program gets follows no redirect, asks no proxy, keeps no cookie and sends no trace of ours
    /// along. It trusts only a certificate this computer trusts.
    /// </summary>
    [Test]
    public void TheRealConnection_GoesNowhereElse()
    {
        var options = new AzureVoiceOptions { SpeechKey = MadeUpKey };
        using var voice = new AzureVoice(options, VoiceLimits.Default);

        var handler = voice.Handler as SocketsHttpHandler;

        Assert.That(handler, Is.Not.Null, "it is another kind of connection");
        Assert.Multiple(() =>
        {
            Assert.That(handler?.AllowAutoRedirect, Is.False);
            Assert.That(handler?.UseProxy, Is.False);
            Assert.That(handler?.UseCookies, Is.False);
            Assert.That(handler?.ActivityHeadersPropagator, Is.Null);

            // Either of these, once set, can take a stranger's certificate for Azure's.
            Assert.That(handler?.SslOptions.RemoteCertificateValidationCallback, Is.Null);
            Assert.That(handler?.SslOptions.CertificateChainPolicy, Is.Null);
        });
    }

    /// <summary>When the voice is let go, its connection goes with it.</summary>
    [Test]
    public void LettingTheVoiceGo_EndsItsConnection()
    {
        var azure = new FakeAzure();

        VoiceOver(azure).Dispose();

        Assert.That(azure.IsEnded, Is.True);
    }

    /// <summary>Half a sound, by each way the rest can stay away.</summary>
    private static IEnumerable<TestCaseData> HalfAnswers()
    {
        var half = Half(Wav(OneSecond));
        var ended = new HttpIOException(HttpRequestError.ResponseEnded);
        var reset = new IOException(null, new SocketException());
        var sameAsNoConnection = new HttpRequestException();

        yield return Named("the end came too soon", new AnswerBody(half, ended));
        yield return Named("the connection was reset", new AnswerBody(half, reset));
        yield return Named("the same kind of error as no connection", new AnswerBody(half, sameAsNoConnection));
        yield return Named("it just ended", new AnswerBody(half));
        yield return Named("nothing came at all", new AnswerBody([]));
    }

    /// <summary>Answers the speaker can't play, the last three longer than any sound may be.</summary>
    private static IEnumerable<TestCaseData> NoSounds()
    {
        byte[] morePastTheEnd = [.. Wav(OneSecond), 0, 0];
        byte[] longestAndMore = [.. Wav(FifteenSeconds), 0, 0];

        yield return Named("another rate", AtAnotherRate(OneSecond));
        yield return Named("a web page", WebPage(HeaderBytes));
        yield return Named("more than its header promises", morePastTheEnd);
        yield return Named("too much at another rate", AtAnotherRate(FifteenSeconds + 2));
        yield return Named("a web page that is too long", WebPage(HeaderBytes + FifteenSeconds));
        yield return Named("the longest sound with more behind it", longestAndMore);
    }

    /// <summary>A sentence with half an emoji at its end, and one with a control character in it.</summary>
    private static IEnumerable<TestCaseData> WordsNoMarkupHolds()
    {
        // Given here and not in a [TestCase], since an attribute's text is kept as UTF-8, and that can't hold half one.
        yield return Named("half an emoji", "a marked sentence \uD83D");
        yield return Named("a control character", "a marked\u0001sentence");
    }

    /// <summary>A sound of this many bytes of samples whose header says 24,000 Hz.</summary>
    private static byte[] AtAnotherRate(int sampleBytes)
    {
        var sound = Wav(sampleBytes);
        BinaryPrimitives.WriteInt32LittleEndian(sound.AsSpan(RateAt), 24_000);
        return sound;
    }

    /// <summary>A web page with this many spaces in it.</summary>
    private static byte[] WebPage(int spaces) => Encoding.UTF8.GetBytes($"<!DOCTYPE html>{new string(' ', spaces)}");

    /// <summary>One case, shown by these words.</summary>
    private static TestCaseData Named(string what, object given) => new TestCaseData(given).SetArgDisplayNames(what);

    /// <summary>A good sound of this many bytes of samples, each unlike the one beside it.</summary>
    private static byte[] Wav(int sampleBytes)
    {
        byte[] samples = [.. Enumerable.Range(0, sampleBytes).Select(at => (byte)(at % 251))];
        return SpeechSound.FromSamples(samples).Wav.ToArray();
    }

    /// <summary>The first half of these bytes.</summary>
    private static byte[] Half(byte[] sent) => sent[..(sent.Length / 2)];

    /// <summary>Why this Azure gave no sound, or none when it gave one.</summary>
    private static async Task<VoiceFailedException?> FailureOfAsync(FakeAzure azure, string key = MadeUpKey)
    {
        using var voice = VoiceOver(azure, key);
        try
        {
            await voice.MakeAsync(Willem, Words, CancellationToken.None).WaitAsync(Patience);
            return null;
        }
        catch (VoiceFailedException failure)
        {
            return failure;
        }
    }

    /// <summary>The voice under test, over a fake Azure, with the made-up key or another one.</summary>
    private static AzureVoice VoiceOver(FakeAzure azure, string key = MadeUpKey) =>
        new(azure, Somewhere, key, VoiceLimits.Default);
}
