using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Azure;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Speaking;

/// <summary>
/// Azure's voice over the connection a program gets, to a server on this computer in Azure's place. Here .NET itself
/// says how an answer broke off, and the key is made up.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class AzureVoiceSocketTests
{
    private const string MadeUpKey = "a-made-up-key";

    /// <summary>
    /// How long a call may take before the test gives up on it. Windows tries a closed port for about two seconds.
    /// </summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private static readonly VoiceProfile Willem =
        new("willem", VoiceProviderName.Azure, "af-ZA-WillemNeural", SpokenLanguage.Afrikaans, null, null);

    /// <summary>A server that hangs up halfway its answer gave half a sound, and that is broken off.</summary>
    [Test]
    public async Task HalfAnAnswer_IsBrokenOff()
    {
        var sound = OneSecond();
        var half = Answer("200 OK", $"Content-Length: {sound.Length}", sound[..(sound.Length / 2)]);
        await using var azure = new OneAnswerServer(half);

        var failure = await FailureOfAsync(azure.Address);

        Assert.Multiple(() =>
        {
            Assert.That(azure.Asked, Does.Contain(MadeUpKey), "the server never heard the request");
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.BrokenOff));
        });
    }

    /// <summary>Where nobody listens there is no answer at all, and that is what it says.</summary>
    [Test]
    public async Task WithNobodyThere_ItIsNotReached()
    {
        // Taken and never listened on, so the port stays ours and no other program can answer there.
        using var taken = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        taken.Bind(new IPEndPoint(IPAddress.Loopback, 0));

        var failure = await FailureOfAsync(new Uri($"http://{taken.LocalEndPoint}/v1"));

        Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.NotReached));
    }

    /// <summary>
    /// A server that sends the caller on to another address is a refusal, and the other address never hears the key.
    /// </summary>
    [Test]
    public async Task ARedirect_IsRefused_AndTheKeyGoesNoFurther()
    {
        // A good sound waits at the second address, so a voice that did go there would come back with it.
        var sound = OneSecond();
        await using var second = new OneAnswerServer(Answer("200 OK", $"Content-Length: {sound.Length}", sound));
        var sentOn = Answer("307 Temporary Redirect", $"Location: {second.Address}\r\nContent-Length: 0", []);
        await using var first = new OneAnswerServer(sentOn);

        var failure = await FailureOfAsync(first.Address);

        // A redirect is followed inside the call, so once that has ended nobody goes there any more.
        Assert.Multiple(() =>
        {
            Assert.That(first.Asked, Does.Contain(MadeUpKey), "the first server never heard the request");
            Assert.That(second.Asked, Is.Null, "the second server heard a request");
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.Refused));
            Assert.That(failure?.StatusCode, Is.EqualTo(307));
        });
    }

    /// <summary>
    /// A program may keep a trace of its own work, and .NET would send that along, with whatever was hung on it. Azure
    /// hears nothing of it: only the voice's own headers travel, and the two every request needs.
    /// </summary>
    [Test]
    public async Task InsideATrace_OnlyTheVoicesOwnHeadersTravel()
    {
        var sound = OneSecond();
        await using var azure = new OneAnswerServer(Answer("200 OK", $"Content-Length: {sound.Length}", sound));
        using var trace = new Activity("a turn").AddBaggage("made-up", "baggage").Start();

        var failure = await FailureOfAsync(azure.Address);

        Assert.Multiple(() =>
        {
            Assert.That(failure, Is.Null);
            Assert.That(HeaderNamesIn(azure.Asked), Is.EquivalentTo(new[]
            {
                "Host", "Ocp-Apim-Subscription-Key", "X-Microsoft-OutputFormat", "User-Agent", "Content-Type",
                "Content-Length"
            }));
        });
    }

    /// <summary>
    /// The names of the headers in this request, whose first line says what is asked and whose last is its body.
    /// </summary>
    private static IEnumerable<string> HeaderNamesIn(string? asked)
    {
        var lines = (asked ?? "").Split(Environment.NewLine);
        return lines.Skip(1).SkipLast(1).Select(line => line.Split(':')[0]);
    }

    /// <summary>One second of silence, as a whole WAV.</summary>
    private static byte[] OneSecond() =>
        SpeechSound.FromSamples(new byte[SpeechSound.BytesPerSecond]).Wav.ToArray();

    /// <summary>An answer as it travels: its status, its headers and these bytes, the last on this line.</summary>
    private static byte[] Answer(string status, string headers, byte[] body) =>
        [.. Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\n{headers}\r\nConnection: close\r\n\r\n"), .. body];

    /// <summary>Why the voice gave no sound from this address, or none when it gave one.</summary>
    private static async Task<VoiceFailedException?> FailureOfAsync(Uri address)
    {
        using var voice = new AzureVoice(AzureVoice.CreateHandler(), address, MadeUpKey, VoiceLimits.Default);
        try
        {
            await voice.MakeAsync(Willem, "a marked sentence", CancellationToken.None).WaitAsync(Patience);
            return null;
        }
        catch (VoiceFailedException failure)
        {
            return failure;
        }
    }
}
