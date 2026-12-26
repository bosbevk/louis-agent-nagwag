using System.Net;
using System.Text;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Speaking.Voices.Azure;

/// <summary>
/// Azure's voice: it sends one sentence with the key and gives back the whole sound, or why there is none.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
public sealed class AzureVoice : IVoiceProvider, IDisposable
{
    /// <summary>What the words are sent as.</summary>
    private const string MarkupType = "application/ssml+xml";

    /// <summary>Azure's name for the one kind of sound the speaker plays.</summary>
    private const string SoundKind = "riff-22050hz-16bit-mono-pcm";

    private readonly HttpClient _client;
    private readonly string _speechKey;
    private readonly VoiceLimits _limits;

    /// <summary>
    /// The voice as these settings have it. A region or a key that can't be used as it is makes no voice.
    /// </summary>
    public AzureVoice(AzureVoiceOptions options, VoiceLimits limits)
        : this(HandlerFor(options), AddressIn(options.Region), options.SpeechKey, limits)
    {
    }

    /// <summary>The voice over a connection and an address of the caller's own. It lets the connection go.</summary>
    internal AzureVoice(HttpMessageHandler handler, Uri endpoint, string speechKey, VoiceLimits limits)
    {
        Handler = handler;
        Endpoint = endpoint;
        _speechKey = speechKey;
        _limits = limits;

        // Whoever asks keeps the time, so the client's own limit would only be a second one.
        _client = new HttpClient(handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
    }

    /// <summary>Where the words and the key are sent.</summary>
    internal Uri Endpoint { get; }

    /// <summary>What carries them there.</summary>
    internal HttpMessageHandler Handler { get; }

    /// <summary>A connection that goes to Azure's address and nowhere else, and sends no trace of ours along.</summary>
    internal static SocketsHttpHandler CreateHandler() => new()
    {
        // A redirect or a proxy could carry the key on to somebody else, and nothing here needs a cookie.
        AllowAutoRedirect = false,
        UseProxy = false,
        UseCookies = false,

        // Inside a trace .NET would add headers of its own, and hand the request, key and all, to any listener here.
        ActivityHeadersPropagator = null
    };

    /// <inheritdoc />
    public VoiceFailure? FindWhyOut(VoiceProfile profile) =>
        string.IsNullOrWhiteSpace(_speechKey) ? VoiceFailure.NoKey : null;

    /// <inheritdoc />
    public async Task<SpeechSound> MakeAsync(VoiceProfile profile, string words, CancellationToken cancellationToken)
    {
        if (FindWhyOut(profile) is { } why) throw new VoiceFailedException(why);

        using var request = RequestFor(profile, words);
        using var answer = await AskAsync(request, cancellationToken);
        if (answer.StatusCode is not HttpStatusCode.OK)
            throw new VoiceFailedException(VoiceFailure.Refused, (int)answer.StatusCode);

        // An answer can stop early without any error, and only the sound's own header tells.
        var sent = await ReadAsync(answer.Content, cancellationToken);
        if (SpeechSound.IsCutShort(sent.Span)) throw new VoiceFailedException(VoiceFailure.BrokenOff);
        if (!SpeechSound.TryRead(sent.Span, out var sound)) throw new VoiceFailedException(VoiceFailure.BadSound);
        return sound;
    }

    /// <summary>Lets the connection go.</summary>
    public void Dispose() => _client.Dispose();

    /// <summary>The connection for these settings, once they are seen to be safe to use.</summary>
    private static SocketsHttpHandler HandlerFor(AzureVoiceOptions options)
    {
        // The start's own check names what is wrong. This one only stops what skipped it, and repeats nothing.
        if (!options.IsRegionPlain || !options.IsKeyPlain) throw new ArgumentException(null, nameof(options));
        return CreateHandler();
    }

    /// <summary>Azure's address for speech in this region.</summary>
    private static Uri AddressIn(string region) =>
        new($"https://{region}.tts.speech.microsoft.com/cognitiveservices/v1");

    /// <summary>What Azure is sent: the words in its markup, the key and the kind of sound.</summary>
    private HttpRequestMessage RequestFor(VoiceProfile profile, string words)
    {
        var markup = new StringContent(SpeechMarkup.For(profile, words), Encoding.UTF8, MarkupType);
        var request = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = markup };

        // Checked by .NET too: a line break in the key would start a header of its own, and its refusal doesn't repeat
        // the key.
        request.Headers.Add("Ocp-Apim-Subscription-Key", _speechKey);
        request.Headers.Add("X-Microsoft-OutputFormat", SoundKind);
        request.Headers.Add("User-Agent", "Nagwag");
        return request;
    }

    /// <summary>Azure's answer as soon as its status is known, with the sound still to come.</summary>
    private async Task<HttpResponseMessage> AskAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (HttpRequestException)
        {
            // .NET's own error can hold another program's words, so none goes into a failure here or below.
            throw new VoiceFailedException(VoiceFailure.NotReached);
        }
    }

    /// <summary>All that Azure sends, up to the longest sound there may be.</summary>
    private async Task<ReadOnlyMemory<byte>> ReadAsync(HttpContent content, CancellationToken cancellationToken)
    {
        // With room for one byte too many, a sound that is too long shows itself and the rest is never waited for.
        var room = new byte[_limits.MostWavBytes + 1];
        int count;
        try
        {
            await using var body = await content.ReadAsStreamAsync(cancellationToken);
            count = await body.ReadAtLeastAsync(room, room.Length, throwOnEndOfStream: false, cancellationToken);
        }
        catch (Exception failure) when (failure is HttpRequestException or IOException)
        {
            throw new VoiceFailedException(VoiceFailure.BrokenOff);
        }

        if (count <= _limits.MostWavBytes) return room.AsMemory(0, count);

        // Too long is only a sound of ours that promises too much. Anything else is no sound, however big it is.
        var isTooLong = SpeechSound.FindPromisedBytes(room) > _limits.MostWavBytes;
        throw new VoiceFailedException(isTooLong ? VoiceFailure.TooLong : VoiceFailure.BadSound);
    }
}
