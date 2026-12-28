using System.Net;
using System.Text.Json;
using LouisAgent.Choices;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Speech;

namespace Nagwag.Devices.Service.IntegrationTests.Guards;

/// <summary>
/// How large a call the service takes, on its real socket: the largest any tool has a use for goes through with room to
/// spare, and one past the limit is turned away before a tool begins.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
[Category("Integration")]
[NonParallelizable]
public sealed class CallSizeTests
{
    /// <summary>The most bytes one call may have, written out so it can't change unseen.</summary>
    private const int Most = 65_536;

    /// <summary>
    /// A family of four, each with a colour of skin: one character as a person counts it, and 19 of a string's own.
    /// </summary>
    private const string Family =
        "\U0001F468\U0001F3FD\u200D\U0001F469\U0001F3FD\u200D\U0001F467\U0001F3FD\u200D\U0001F466\U0001F3FD";

    /// <summary>How long one call may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The longest text the speaker takes, of the longest characters people use.</summary>
    private static readonly string LongestText =
        string.Concat(Enumerable.Repeat(Family, SpeechLimits.MaxCharactersRange.Most));

    /// <summary>
    /// The largest call there is, the longest text written the longest way, is said, and is under half the limit.
    /// </summary>
    [Test]
    public async Task TheLongestTextThereIs_IsSaid_WithRoomToSpare()
    {
        byte[] call = SpeakCall(LongestText);
        await using var eye = await SpeakingEyeAsync();

        var status = await SendAsync(eye, new ByteArrayContent(call));

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(eye.Speaker.Said.Select(said => said.Text), Is.EqualTo(new[] { LongestText }));
            Assert.That(call, Has.Length.InRange(20_000, Most / 2));
        });
    }

    /// <summary>
    /// A call of exactly the limit is carried out, and one a byte longer never reaches its tool, whether it says its
    /// length beforehand or not. In chunks, the few bytes that mark each chunk count too.
    /// </summary>
    [TestCase(Most, false, HttpStatusCode.OK, 1)]
    [TestCase(Most - 100, true, HttpStatusCode.OK, 1)]
    [TestCase(Most + 1, false, HttpStatusCode.RequestEntityTooLarge, 0)]
    [TestCase(Most + 1, true, HttpStatusCode.RequestEntityTooLarge, 0)]
    public async Task ACall_IsTakenUpToTheLimit_AndNotAByteFurther(int length, bool inChunks, HttpStatusCode answer,
        int said)
    {
        await using var eye = await SpeakingEyeAsync();

        // Blanks after a call are part of it and change nothing it asks, so only its size is judged.
        byte[] call = [.. SpeakCall("Hello, this is Nagwag."), .. Enumerable.Repeat((byte)' ', length)];
        var sent = new ByteArrayContent(call, 0, length);
        var status = await SendAsync(eye, sent, inChunks);

        Assert.That((status, eye.Speaker.Said.Count), Is.EqualTo((answer, said)));
    }

    /// <summary>An Eye in an alert, a state it may speak in.</summary>
    private static async Task<PretendEye> SpeakingEyeAsync()
    {
        var eye = await PretendEye.StartAsync();
        await eye.RaiseAlertAsync();
        return eye;
    }

    /// <summary>Sends the Eye this body as a call, and gives the answer's status once the call is over.</summary>
    private static async Task<HttpStatusCode> SendAsync(PretendEye eye, ByteArrayContent body, bool inChunks = false)
    {
        using var client = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, eye.Address);
        request.Content = body;
        request.Content.Headers.ContentType = new("application/json");
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        request.Headers.TransferEncodingChunked = inChunks;

        using var answer = await client.SendAsync(request).WaitAsync(Patience);
        await answer.Content.ReadAsStringAsync().WaitAsync(Patience);
        return answer.StatusCode;
    }

    /// <summary>The call that says this text, with each character that isn't plain written out as its number.</summary>
    private static byte[] SpeakCall(string text)
    {
        var speak = new CallToolRequestParams
        {
            Name = DeviceTool.AudioSpeak.Wire(),
            Arguments = new Dictionary<string, JsonElement> { ["text"] = JsonSerializer.SerializeToElement(text) }
        };
        var request = new JsonRpcRequest
        {
            Id = new RequestId(1),
            Method = RequestMethods.ToolsCall,
            Params = JsonSerializer.SerializeToNode(speak, McpJsonUtilities.DefaultOptions)
        };

        // The node's own text, since the SDK's settings write an emoji as it is, which is shorter.
        var whole = JsonSerializer.SerializeToNode<JsonRpcMessage>(request, McpJsonUtilities.DefaultOptions)!;
        return JsonSerializer.SerializeToUtf8Bytes(whole);
    }
}
