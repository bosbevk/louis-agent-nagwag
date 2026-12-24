using System.Collections.Concurrent;
using System.Text.Json;
using LouisAgent.Choices;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Photos;

/// <summary>
/// A server that speaks the Eye's protocol and has one picture to give, on a port of its own. A test can put something
/// else in the place of any answer, and see how often each was asked for.
/// </summary>
internal sealed class StagedEye : IAsyncDisposable
{
    /// <summary>What the staged Eye says of its picture.</summary>
    public const string Sentence = "Taken at 2026-12-24T20:15:00Z, facing pan 0 and tilt 0 degrees.";

    private const string PictureAddress = "nagwag://camera/staged/frames/one";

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

    /// <summary>Stops it and lets its port go.</summary>
    public ValueTask DisposeAsync() => _server.DisposeAsync();

    /// <summary>Keeps what was asked, and answers it as the test staged it or truly.</summary>
    private async Task HearAsync(HttpContext context, RequestDelegate next)
    {
        var method = await ReadMethodAsync(context.Request);
        _heard.Enqueue(method);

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
        return asked.RootElement.GetProperty("method").GetString()!;
    }

    /// <summary>The answer to a picture taken, as the device gives it.</summary>
    private CallToolResult Take()
    {
        var link = new ResourceLinkBlock
        {
            Uri = PictureAddress,
            Name = "one",
            Size = _picture.Length
        };
        return new CallToolResult { Content = [link, new TextContentBlock { Text = Sentence }] };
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
