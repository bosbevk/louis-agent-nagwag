using System.Text.Json;
using LouisAgent.Choices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Devices.Service.Tests.Guards;

/// <summary>
/// A camera_set_pan call sent straight to the service's /mcp, with the Host and Origin a test names, as a browser or
/// a stranger could send them. The test gets back the answer's status.
/// </summary>
internal static class PanRequest
{
    /// <summary>What a Streamable HTTP client must say it accepts.</summary>
    private const string Accepts = "application/json, text/event-stream";

    /// <summary>
    /// Asks the camera to turn to these degrees, with this Host, or none at all when it is null, and these Origin
    /// values, or none.
    /// </summary>
    public static async Task<int> SendAsync(TestServer server, int degrees, string? host, params string[] origins)
    {
        var body = BodyOf(degrees);

        var answered = await server.SendAsync(context =>
        {
            var request = context.Request;
            request.Method = HttpMethods.Post;
            request.Path = "/mcp";
            request.ContentType = "application/json";
            request.Headers.Accept = Accepts;
            request.Body = new MemoryStream(body);

            // The test server fills in Host from its own address, so the test's Host replaces it, and none takes it
            // out.
            if (host is null)
                request.Headers.Remove(HeaderNames.Host);
            else
                request.Headers.Host = host;

            if (origins.Length > 0)
                request.Headers.Origin = new StringValues(origins);
        });

        // The answer is read to its end, so a pan the service carried out has finished before the test looks.
        using var answer = new StreamReader(answered.Response.Body);
        await answer.ReadToEndAsync();
        return answered.Response.StatusCode;
    }

    /// <summary>The JSON-RPC request that calls the pan tool with these degrees.</summary>
    private static byte[] BodyOf(int degrees)
    {
        var arguments =
            new Dictionary<string, JsonElement> { ["degrees"] = JsonSerializer.SerializeToElement(degrees) };
        var call = new CallToolRequestParams
        {
            Name = DeviceTool.CameraSetPan.Wire(),
            Arguments = arguments
        };
        var request = new JsonRpcRequest
        {
            Id = new RequestId(1),
            Method = RequestMethods.ToolsCall,
            Params = JsonSerializer.SerializeToNode(call, McpJsonUtilities.DefaultOptions)
        };
        return JsonSerializer.SerializeToUtf8Bytes<JsonRpcMessage>(request, McpJsonUtilities.DefaultOptions);
    }
}
