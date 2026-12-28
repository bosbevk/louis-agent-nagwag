using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using LouisAgent.Choices;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Photos;

/// <summary>
/// A server that speaks the Eye's protocol and has one picture to give, on a port of its own. A test can put something
/// else in the place of any answer, and see how often each was asked for.
/// </summary>
internal sealed class StagedEye : IAsyncDisposable
{
    /// <summary>What the caller's answer to a question of the Eye's own is counted and staged as.</summary>
    public const string Answer = "answer";

    /// <summary>The header a session's name travels in.</summary>
    private const string SessionHeader = "Mcp-Session-Id";

    /// <summary>What it says of its picture.</summary>
    private const string Sentence = "Taken at 2026-12-24T20:15:00Z, facing pan 0 and tilt 0 degrees.";

    private const string PictureAddress = "nagwag://camera/staged/frames/one";

    /// <summary>How the protocol's messages are written and read.</summary>
    private static readonly JsonSerializerOptions Wire = McpJsonUtilities.DefaultOptions;

    private readonly ConcurrentQueue<string> _heard = new();
    private readonly ConcurrentDictionary<string, Func<HttpContext, RequestDelegate, Task>> _staged = new();
    private readonly byte[] _picture;
    private readonly WebApplication _server;

    /// <summary>A server with this picture, not started yet.</summary>
    private StagedEye(byte[] picture)
    {
        _picture = picture;
        var capture = new McpServerToolCreateOptions { Name = DeviceTool.CameraCaptureFrame.Wire() };
        var frame = new McpServerResourceCreateOptions
        {
            Name = DeviceResource.CameraFrame.Wire(),
            UriTemplate = PictureAddress
        };

        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddMcpServer()
            .WithHttpTransport(http => http.Stateless = true)
            .WithTools([McpServerTool.Create(Take, capture)])
            .WithResources([McpServerResource.Create(Fetch, frame)]);
        _server = builder.Build();
        _server.Use(HearAsync);
        _server.MapMcp("/mcp");
    }

    /// <summary>Where it answers.</summary>
    public Uri Address => new($"{_server.Urls.Single()}/mcp");

    /// <summary>How many requests it got, of any kind.</summary>
    public int Heard => _heard.Count;

    /// <summary>Whether it no longer has the picture when that is fetched.</summary>
    public bool HasLetGo { get; set; }

    /// <summary>What it says when it refuses to take a picture, or none while it takes one.</summary>
    public string? Refusal { get; set; }

    /// <summary>The strip it tells of beside its picture, or none, as an Eye that says nothing of one.</summary>
    public StripReply? Strip { get; set; }

    /// <summary>What it puts beside the words of its refusal, in the answer's <c>_meta</c>, or none.</summary>
    public JsonObject? RefusalMeta { get; set; }

    /// <summary>Starts a server with this picture.</summary>
    public static async Task<StagedEye> StartAsync(byte[] picture)
    {
        var eye = new StagedEye(picture);
        await eye._server.StartAsync();
        return eye;
    }

    /// <summary>How many times it was asked for this, by the protocol's own name for it.</summary>
    public int CountOf(string method) => _heard.Count(heard => heard == method);

    /// <summary>Has this happen when it is asked for this. It may still go on to the true answer.</summary>
    public void Stage(string method, Func<HttpContext, RequestDelegate, Task> happens) => _staged[method] = happens;

    /// <summary>Has it refuse every picture as the device does when its state changed under the call.</summary>
    public void CutOffEveryPicture()
    {
        Refusal = "The camera's state changed while this call ran; ask again.";
        RefusalMeta = RefusalNote.MetaOf(ToolRefusal.StateChanged);
    }

    /// <summary>Holds a request for as long as whoever asked still waits.</summary>
    public static Task NeverAnswerAsync(HttpContext context, RequestDelegate next) =>
        Task.Delay(Timeout.InfiniteTimeSpan, context.RequestAborted);

    /// <summary>Has it know only the protocol's earlier versions, so the caller has to agree on one of those.</summary>
    public void SpeakAnEarlierVersion() =>
        Stage(RequestMethods.ServerDiscover, (context, _) =>
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        });

    /// <summary>Has it open a session, as an earlier version may, and never answer the goodbye that ends one.</summary>
    public void KeepASession()
    {
        SpeakAnEarlierVersion();
        Stage(RequestMethods.Initialize, (context, next) =>
        {
            context.Response.Headers[SessionHeader] = "staged";
            return next(context);
        });
        Stage(HttpMethods.Delete, NeverAnswerAsync);
    }

    /// <summary>Has it ask the caller this many things of its own before it says it took its picture.</summary>
    public void AskFirst(int times) =>
        Stage(RequestMethods.ToolsCall, async (context, _) =>
        {
            var asked = await JsonSerializer.DeserializeAsync<JsonRpcMessage>(context.Request.Body, Wire);
            var taken = new JsonRpcResponse
            {
                Id = ((JsonRpcRequest)asked!).Id,
                Result = JsonSerializer.SerializeToNode(Take(), Wire)
            };

            context.Response.ContentType = "text/event-stream";
            for (var own = 0; own < times; own++)
            {
                var question = new JsonRpcRequest
                {
                    Id = new RequestId($"own-{own}"),
                    Method = "staged/question"
                };
                await SayAsync(context, question);
            }

            await SayAsync(context, taken);
        });

    /// <summary>Stops it and lets its port go.</summary>
    public ValueTask DisposeAsync() => _server.DisposeAsync();

    /// <summary>Keeps what was asked, and answers it as the test staged it or truly.</summary>
    private async Task HearAsync(HttpContext context, RequestDelegate next)
    {
        var method = await ReadMethodAsync(context.Request);
        _heard.Enqueue(method);
        // The server under it keeps no sessions, and refuses a request that names one.
        context.Request.Headers.Remove(SessionHeader);

        if (_staged.TryGetValue(method, out var happens)) await happens(context, next);
        else await next(context);
    }

    /// <summary>What a request asks for, by the protocol's name for it, with its body left to be read again.</summary>
    private static async Task<string> ReadMethodAsync(HttpRequest request)
    {
        // Only a posted request carries a question; the others are told apart by the web's own name for them.
        if (!HttpMethods.IsPost(request.Method)) return request.Method;

        request.EnableBuffering();
        using var asked = await JsonDocument.ParseAsync(request.Body);
        request.Body.Position = 0;
        return asked.RootElement.TryGetProperty("method", out var method) ? method.GetString()! : Answer;
    }

    /// <summary>Sends one message of the protocol, in an answer that may hold more of them.</summary>
    private static Task SayAsync(HttpContext context, JsonRpcMessage message) =>
        context.Response.WriteAsync($"data: {JsonSerializer.Serialize(message, Wire)}\n\n");

    /// <summary>The answer to a picture taken or refused, as the device gives it.</summary>
    private CallToolResult Take()
    {
        if (Refusal is { } said)
            return new CallToolResult
            {
                IsError = true,
                Content = [new TextContentBlock { Text = said }],
                Meta = RefusalMeta
            };

        var link = new ResourceLinkBlock
        {
            Uri = PictureAddress,
            Name = "one",
            Size = _picture.Length,
            Meta = Strip is { } strip ? NoteOf(strip) : null
        };
        return new CallToolResult { Content = [link, new TextContentBlock { Text = Sentence }] };
    }

    /// <summary>The note a picture's link carries, for a picture with this strip.</summary>
    private static JsonObject NoteOf(StripReply strip)
    {
        var takenAt = new DateTimeOffset(2026, 12, 24, 20, 15, 0, TimeSpan.Zero);
        return new FrameReply(takenAt, null, IsAdjusted: false, PictureReading.NotSaid, strip).WriteMeta();
    }

    /// <summary>The picture, or the device's own answer for one it no longer has.</summary>
    private ReadResourceResult Fetch(McpServer server)
    {
        if (HasLetGo) throw ResourceNotFound.For(PictureAddress, server.NegotiatedProtocolVersion);

        return new ReadResourceResult
        {
            Contents = [BlobResourceContents.FromBytes(_picture, PictureAddress, "image/jpeg")]
        };
    }
}
